using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Authorize(Roles = "Admin,Technician,ServiceCenter,CompanyAdmin,Individual")]
[Route("provider-ai-assistant")]
public class ProviderAiController(ApplicationDbContext db, OllamaService ollama, AiPromptService prompts, AISubscriptionService subscriptions, ChatbotDataService data, ChatbotIntentService intents, ChatbotContextService context) : Controller
{
    // Bound total work (including database queries) per application instance.
    private static readonly SemaphoreSlim WorkSlots = new(8, 8);
    // Fixed-size striped locks avoid unbounded per-user lock allocation.
    private static readonly SemaphoreSlim[] WorkLocks = Enumerable.Range(0, 128).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    private SemaphoreSlim WorkLock() => WorkLocks[(int)((uint)StringComparer.Ordinal.GetHashCode(Guest ? HttpContext.Session.Id : UserId) % (uint)WorkLocks.Length)];
    private static readonly ChatbotRateGate RateGate = new();
    private bool Guest => User.Identity?.IsAuthenticated != true;
    private string RoleName => Guest ? "Visitor" : User.IsInRole("CompanyAdmin") ? "Company" : User.IsInRole("Admin") ? "Admin" : User.IsInRole("Technician") ? "Technician" : User.IsInRole("ServiceCenter") ? "ServiceCenter" : "Individual";
    private string Marker => "Workspace:" + RoleName + (WorkMode ? ":Work" : "");
    private bool WorkMode => Request.Query["mode"] == "work";
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> CanUseAsync()
    {
        var now = DateTime.UtcNow;
        if (Guest) return WorkMode;
        if (string.IsNullOrEmpty(UserId) || !new[] { "Admin", "Technician", "ServiceCenter", "CompanyAdmin", "Individual" }.Any(User.IsInRole)) return false;
        if (RoleName == "Admin") return true;
        if (RoleName == "Individual") return WorkMode;
        if (RoleName == "Company") return WorkMode && await db.ProviderSubscriptions.AnyAsync(s => s.Company != null && s.Company.UserId == UserId && !s.Company.IsRejected && (!s.Company.RequiresVerification || s.Company.IsApproved) && s.IsActive && s.Plan.IsActive && s.Plan.ProviderType == "Company" && s.StartDate <= now && (s.TrialEndDate >= now || s.PaidUntil >= now));
        if (RoleName == "Technician")
            return await db.ProviderSubscriptions.AnyAsync(s => s.Technician != null && s.Technician.UserId == UserId && s.Technician.IsApproved && !s.Technician.IsRejected && s.IsActive && s.Plan.IsActive && (s.TrialEndDate >= now || s.PaidUntil >= now));
        return await db.ProviderSubscriptions.AnyAsync(s => s.ServiceCenter != null && s.ServiceCenter.UserId == UserId && (!s.ServiceCenter.RequiresVerification || s.ServiceCenter.IsApproved) && !s.ServiceCenter.IsRejected && s.IsActive && s.Plan.IsActive && (s.TrialEndDate >= now || s.PaidUntil >= now));
    }

    private IQueryable<AIConversation> Conversations()
    {
        var sessionMarker = AiChatSession.GetMarker(HttpContext);
        var workspace = Marker;
        return db.AIConversations.Include(c => c.Messages).Where(c => c.UserId == UserId && c.Messages.Any(m => m.Sender == "System" && m.Content == workspace) && c.Messages.Any(m => m.Sender == "System" && m.Content == sessionMarker));
    }

    private record GuestTurn(string Sender, string Content);
    private AIConversation GuestConversation()
    {
        var chat = new AIConversation();
        var raw = HttpContext.Session.GetString("hm-chat-guest-history");
        if (raw != null) {
            var turns = System.Text.Json.JsonSerializer.Deserialize<List<GuestTurn>>(raw) ?? new();
            foreach (var turn in turns) chat.Messages.Add(new AIMessage { Sender = turn.Sender, Content = turn.Content });
        }
        return chat;
    }
    private static string Local(string en, string ar) => System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft ? ar : en;
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index(int? id)
    {
        if (!await CanUseAsync()) return StatusCode(403);
        if (Guest) { ViewBag.RoleName = "Visitor"; ViewBag.WorkMode = true; return View("~/Views/ProviderAi/Index.cshtml", GuestConversation()); }
        var conversation = id.HasValue ? await Conversations().FirstOrDefaultAsync(c => c.AIConversationId == id) : await Conversations().OrderByDescending(c => c.AIConversationId).FirstOrDefaultAsync();
        if (id.HasValue && conversation == null) return NotFound();
        ViewBag.RoleName = RoleName;
        ViewBag.WorkMode = WorkMode;
        return View("~/Views/ProviderAi/Index.cshtml", conversation);
    }

    [HttpGet("subscription")]
    public async Task<IActionResult> SubscriptionStatus()
    {
        if (!await CanUseAsync()) return StatusCode(403);
        return Json(await subscriptions.GetStatusAsync(UserId));
    }

    [AllowAnonymous]
    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NewChat()
    {
        if (!await CanUseAsync()) return StatusCode(403);
        if (Guest) { HttpContext.Session.Remove("hm-chat-guest-history"); return RedirectToAction(nameof(Index), new { mode = "work" }); }
        var conversation = new AIConversation { UserId = UserId };
        conversation.Messages.Add(new AIMessage { Sender = "System", Content = Marker }); conversation.Messages.Add(new AIMessage { Sender = "System", Content = AiChatSession.GetMarker(HttpContext) });
        db.AIConversations.Add(conversation);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { id = conversation.AIConversationId, mode = WorkMode ? "work" : null });
    }

    [AllowAnonymous]
    [HttpPost("ask")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(int? id, string question, string? featureName, Microsoft.AspNetCore.Http.IFormFile? image)
    {
        if (!await CanUseAsync()) return StatusCode(403);
        var rateKey = Guest ? "guest:" + (HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown") : "user:" + UserId;
        if (!RateGate.TryAcquire(rateKey, Guest ? 15 : 30)) return BusyRedirect(id);
        
        var gate = WorkLock();
        if (!await gate.WaitAsync(0, HttpContext.RequestAborted)) return BusyRedirect(id);
        try {
            if (!await WorkSlots.WaitAsync(0, HttpContext.RequestAborted)) return BusyRedirect(id);
            var originalCulture = System.Globalization.CultureInfo.CurrentUICulture;
            try
            {
                System.Globalization.CultureInfo.CurrentUICulture = ChatbotLanguage.AnswerCulture(question);
                return await AskCore(id, question, featureName, image);
            }
            catch (Exception ex) when (ex is DbUpdateException or System.Data.Common.DbException or TimeoutException) {
                db.ChangeTracker.Clear();
                TempData["AiError"] = Local("Service temporarily unavailable. Please try again.", "الخدمة غير متاحة مؤقتاً. حاول مرة أخرى.");
                return RedirectToAction(nameof(Index), new { id, mode = WorkMode ? "work" : null });
            }
            finally { System.Globalization.CultureInfo.CurrentUICulture = originalCulture; WorkSlots.Release(); }
        }
        finally { gate.Release(); }
    }

    private IActionResult BusyRedirect(int? id)
    {
        TempData["AiError"] = Local("Assistant is busy. Please try again shortly.", "المساعد مشغول حالياً. حاول مرة أخرى بعد قليل.");
        return RedirectToAction(nameof(Index), new { id, mode = WorkMode ? "work" : null });
    }

    private async Task<IActionResult> AskCore(int? id, string question, string? featureName, Microsoft.AspNetCore.Http.IFormFile? image)
    {
        IActionResult Back(int? conversationId) => RedirectToAction(nameof(Index), new { id = conversationId, mode = WorkMode ? "work" : null });
        IActionResult Error(string en, string ar) { TempData["AiError"] = Local(en, ar); return Back(id); }
        if (!await CanUseAsync()) return StatusCode(403);
        if (string.IsNullOrWhiteSpace(question) || question.Length > 1200)
            return Error("Enter a question of up to 1200 characters.", "أدخل سؤالاً لا يتجاوز 1200 حرف.");
        question = question.Trim();
        if (!Enum.TryParse<AIFeature>(featureName ?? "BasicDiagnosis", out var feature) || !Enum.IsDefined(feature) || feature is AIFeature.MaintenanceHistoryAnalysis or AIFeature.RepairOrReplace)
            return BadRequest();
        if (WorkMode && (image != null || feature != AIFeature.GeneralQuestions)) return BadRequest();

        var guestCount = Guest ? HttpContext.Session.GetInt32("hm-chat-guest-count") ?? 0 : 0;
        if (Guest && guestCount >= 15) return Error("Guest limit reached. Sign in to continue.", "وصلت للحد المسموح للزائر. سجل الدخول للمتابعة.");
        var conversation = Guest ? GuestConversation() : id.HasValue
            ? await Conversations().FirstOrDefaultAsync(c => c.AIConversationId == id) : new AIConversation { UserId = UserId };
        if (conversation == null) return NotFound();
        string? encodedImage = null;
        if (feature == AIFeature.ImageAnalysis)
        {
            if (image == null || image.Length <= 0 || image.Length > AiImageInput.MaxBytes)
                return Error("Choose a JPG or PNG image up to 4 MB.", "اختر صورة JPG أو PNG بحجم لا يتجاوز 4 ميغابايت.");
            using var buffer = new MemoryStream();
            await image.CopyToAsync(buffer, HttpContext.RequestAborted);
            var bytes = buffer.ToArray();
            if (!AiImageInput.IsValidBytes(bytes)) return Error("Invalid image.", "صورة غير صالحة.");
            encodedImage = Convert.ToBase64String(bytes);
        }
        else if (image != null) return BadRequest();

        long usageId = 0;
        bool saved = false;
        async Task<bool> ReserveAsync(AIFeature requestedFeature)
        {
            if (Guest || RoleName == "Admin" || usageId != 0) return true;
            var usage = await subscriptions.TryUseAsync(UserId, requestedFeature);
            usageId = usage.UsageId;
            if (!usage.Allowed) TempData["AiError"] = usage.Reason == "PremiumRequired"
                ? Local("This feature requires Premium.", "تحتاج هذه الميزة إلى اشتراك مميز.")
                : Local("Daily AI message limit reached. You can still use direct workspace shortcuts.", "بلغت الحد اليومي للذكاء الاصطناعي. يمكنك استخدام اختصارات السجلات المباشرة.");
            return usage.Allowed;
        }

        try
        {
            string? answer = null;
            bool isWorkResult = false, requestQueried = false, branchQueried = false;
            int? resolvedRequestId = null, resolvedBranchId = null;
            if (WorkMode)
            {
                // Normalize Arabic-Indic digits before extracting explicit request references.
                var normalized = string.Concat(question.Select(c => c is >= '٠' and <= '٩' ? (char)('0' + c - '٠') : c is >= '۰' and <= '۹' ? (char)('0' + c - '۰') : c));
                var refs = System.Text.RegularExpressions.Regex.Matches(normalized, @"(?i)\bHM\s*-\s*([0-9]+)\b|(?:request\s*(?:number|#)|رقم\s*الطلب)\s*[:#]?\s*([0-9]+)");
                if (!Guest && refs.Count == 1 && int.TryParse(refs[0].Groups[1].Success ? refs[0].Groups[1].Value : refs[0].Groups[2].Value, out var requestId))
                {
                    (answer, resolvedRequestId) = await data.RequestStatusAsync(requestId, RoleName, UserId);
                    requestQueried = true;
                    isWorkResult = true;
                }
                else if (!Guest && refs.Count > 1)
                    answer = Local("Please ask about one request number at a time.", "يرجى الاستعلام عن رقم طلب واحد في كل مرة.");

                if (answer == null)
                {
                    var operations = ChatbotOperations.ForRole(RoleName);
                    var exact = ChatbotOperations.Exact(question, operations) ?? (Guest ? ChatbotIntentService.PublicIntent(question) : ChatbotOperations.AccountIntent(question, RoleName));
                    string[] plan;
                    if (exact != null) plan = [exact];
                    else
                    {
                        if (!await ReserveAsync(AIFeature.GeneralQuestions)) return Back(id);
                        var choices = operations.Select(o => (Code: o.Code, Description: o.Description))
                            .Concat(ChatbotIntentService.GuideOperations).ToArray();
                        plan = await intents.PlanAsync(question, conversation, choices.Select(c => c.Code).ToArray(),
                            string.Join("; ", choices.Select(c => c.Code + " = " + c.Description)), HttpContext.RequestAborted);
                    }

                    var answers = new List<string>();
                    foreach (var intent in plan)
                    {
                        if (intent.StartsWith("guide_", StringComparison.Ordinal) || intent == "other")
                            answers.Add(await intents.GuideAnswerForIntentAsync(intent, RoleName));
                        else if (intent == "request_followup")
                        {
                            requestQueried = true;
                            if (context.PreviousRequest(conversation) is int priorId)
                            {
                                var result = await data.RequestStatusAsync(priorId, RoleName, UserId);
                                answers.Add(result.Answer); resolvedRequestId = result.RequestId; isWorkResult = true;
                            }
                            else answers.Add(Local("Please provide a request number (HM-...).", "يرجى تحديد رقم الطلب (HM-...)."));
                        }
                        else if (RoleName == "Company" && intent is ("highest_branch" or "highest_branch_device" or "previous_branch_device"))
                        {
                            branchQueried = true;
                            var prior = intent == "previous_branch_device" ? context.PreviousBranch(conversation) : null;
                            if (intent == "previous_branch_device" && !prior.HasValue)
                                answers.Add(Local("Please identify the branch first.", "يرجى تحديد الفرع أولاً."));
                            else
                            {
                                var result = await data.BranchCostsAsync(UserId, prior, intent != "highest_branch");
                                answers.Add(result.Answer); resolvedBranchId = result.BranchId; isWorkResult = true;
                            }
                        }
                        else if (intent == "notifications" && !Guest)
                        { answers.Add(await data.NotificationsAsync(UserId)); isWorkResult = true; }
                        else if (operations.FirstOrDefault(o => o.Code == intent) is { } operation && !string.IsNullOrEmpty(operation.Query))
                        {
                            var result = await data.WorkAnswerAsync(operation.Query, RoleName, UserId);
                            if (result != null) { answers.Add(result); isWorkResult = true; }
                        }
                    }
                    answer = answers.Count > 0 ? ChatbotResponseService.Compose(answers) : await intents.GuideAnswerForIntentAsync("other", RoleName);
                    // A combined answer cannot be represented by a single result-card navigation link.
                    if (answers.Count > 1) isWorkResult = false;
                }
            }
            else
            {
                if (image == null) answer = await data.WorkAnswerAsync(question, RoleName, UserId);
                isWorkResult = answer != null;
                if (answer == null)
                {
                    if (!await ReserveAsync(feature)) return Back(id);
                    var history = conversation.Messages.Where(m => m.Sender is "User" or "AI")
                        .OrderBy(m => m.AIMessageId).TakeLast(8).Select(m => new OllamaService.ChatMessage(m.Sender == "User" ? "user" : "assistant", m.Content)).ToList();
                    history.Add(new("user", question));
                    answer = feature == AIFeature.ImageAnalysis
                        ? await ollama.AskImageAsync(prompts.GetPrompt(RoleName) + " " + AiImageInput.Instructions, question, encodedImage!)
                        : await ollama.AskAsync(prompts.GetPrompt(RoleName) + "\n" + AiFeatureInstructions.For(feature) + "\nDo not claim access to service records or warranty decisions. Ask for appliance details if needed. Do not provide hazardous repair instructions.", history);
                }
            }
            if (string.IsNullOrWhiteSpace(answer)) return Error("No answer received. Try again.", "لم تصل إجابة. حاول مرة أخرى.");
            conversation.Messages.Add(new AIMessage { Sender = "User", Content = question });
            conversation.Messages.Add(new AIMessage { Sender = isWorkResult ? "Work" : "AI", Content = answer });
            if (Guest)
            {
                HttpContext.Session.SetInt32("hm-chat-guest-count", guestCount + 1);
                HttpContext.Session.SetString("hm-chat-guest-history", System.Text.Json.JsonSerializer.Serialize(conversation.Messages.TakeLast(12).Select(m => new GuestTurn(m.Sender, m.Content))));
                await HttpContext.Session.CommitAsync();
                saved = true;
                return Back(null);
            }
            if (conversation.AIConversationId == 0)
            {
                conversation.Messages.Add(new AIMessage { Sender = "System", Content = Marker });
                conversation.Messages.Add(new AIMessage { Sender = "System", Content = AiChatSession.GetMarker(HttpContext) });
                db.AIConversations.Add(conversation);
            }
            // Preserve the last referenced request through unrelated questions; clear only when an explicit lookup fails.
            if (requestQueried) context.RememberRequest(conversation, resolvedRequestId);
            if (branchQueried) context.RememberBranch(conversation, resolvedBranchId);
            await db.SaveChangesAsync();
            saved = true;
            return Back(conversation.AIConversationId);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException or KeyNotFoundException or TimeoutException)
        {
            return Error("AI temporarily unavailable. Check Ollama or use a direct shortcut.", "المساعد غير متاح مؤقتاً. تحقق من Ollama أو استخدم أحد الاختصارات المباشرة.");
        }
        finally
        {
            if (!saved && usageId > 0)
            {
                db.ChangeTracker.Clear();
                await subscriptions.RefundAsync(UserId, usageId);
            }
        }
    }
}
