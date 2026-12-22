using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Authorize(Roles = "Admin,Technician,ServiceCenter,CompanyAdmin")]
[Route("provider-ai-assistant")]
public class ProviderAiController(ApplicationDbContext db, OllamaService ollama, AiPromptService prompts, AISubscriptionService subscriptions) : Controller
{
    private string RoleName => User.IsInRole("CompanyAdmin") ? "Company" : User.IsInRole("Admin") ? "Admin" : User.IsInRole("Technician") ? "Technician" : "ServiceCenter";
    private string Marker => "Workspace:" + RoleName + (WorkMode ? ":Work" : "");
    private bool WorkMode => Request.Query["mode"] == "work";
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> CanUseAsync()
    {
        var now = DateTime.UtcNow;
        if (string.IsNullOrEmpty(UserId)) return false;
        if (RoleName == "Admin") return true;
        if (RoleName == "Company") return WorkMode && await db.Companies.AnyAsync(c => c.UserId == UserId && !c.IsRejected && (!c.RequiresVerification || c.IsApproved));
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

    // Read-only, role-scoped data. Never send customer identities to the AI.
    private async Task<string?> WorkAnswerAsync(string question)
    {
        if (RoleName == "Company") return await CompanyAnswerAsync(question);
        var q = question.Trim().ToLowerInvariant().TrimEnd('?', '؟', '.');
        bool Has(params string[] terms) => terms.Any(term => q.Contains(term));
        bool ar = System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;
        string T(string en, string arabic) => ar ? arabic : en;
        var requests = db.ServiceRequests.AsNoTracking();
        if (RoleName == "Technician") requests = requests.Where(r => r.Technician != null && r.Technician.UserId == UserId);
        if (RoleName == "ServiceCenter") requests = requests.Where(r => r.ServiceCenter != null && r.ServiceCenter.UserId == UserId);
        var today = JordanTime.Today;
        var month = new DateTime(today.Year, today.Month, 1);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
        var monthUtc = TimeZoneInfo.ConvertTimeToUtc(month, zone);
        string Status(string value) => ar ? value switch {
            "Pending" => "قيد الانتظار", "Assigned" => "تم التعيين", "WaitingApproval" => "بانتظار الموافقة",
            "InProgress" => "قيد التنفيذ", "Completed" => "مكتمل", "Rejected" => "مرفوض", "Cancelled" => "ملغى",
            "RepairStarted" => "بدأ الإصلاح", "OnTheWay" => "في الطريق", _ => "حالة أخرى" } : value;
        if (RoleName == "Technician" && Has("appointments", "schedule", "مواعيد", "جدولي"))
        {
            var rows = await requests.Where(r => r.PreferredDate >= today && r.PreferredDate < today.AddDays(1) && r.RequestStatus != "Completed" && r.RequestStatus != "Cancelled" && r.RequestStatus != "Rejected").OrderBy(r => r.PreferredTime).Select(r => new {r.ServiceRequestId, r.PreferredTime, r.RequestStatus}).Take(30).ToListAsync();
            return T("Today's appointments", "مواعيد اليوم") + "\n" + (rows.Count == 0 ? T("No appointments.", "لا توجد مواعيد.") : string.Join("\n", rows.Select(r => $"HM-{r.ServiceRequestId}: {r.PreferredTime} — {Status(r.RequestStatus)}")));
        }
        if (Has("pending requests", "waiting for approval", "active repairs", "الطلبات الجديدة", "بانتظار الموافقة", "الإصلاحات النشطة"))
        {
            var status = Has("approval", "الموافقة") ? "WaitingApproval" : Has("active", "النشطة") ? "InProgress" : "Pending";
            var rows = await requests.Where(r => r.RequestStatus == status).OrderByDescending(r => r.CreatedAt).Select(r => new {r.ServiceRequestId, r.ProblemTitle}).Take(20).ToListAsync();
            return T("Matching requests", "الطلبات المطابقة") + "\n" + (rows.Count == 0 ? T("No matching requests.", "لا توجد طلبات مطابقة.") : string.Join("\n", rows.Select(r => $"HM-{r.ServiceRequestId}: {r.ProblemTitle.Replace("\n", " ").Replace("\r", " ")}")));
        }
        if (Has("subscription", "اشتراك"))
        {
            var subs = db.ProviderSubscriptions.AsNoTracking();
            if (RoleName == "Admin") {
                var now = DateTime.UtcNow;
                var active = subs.Where(s => s.IsActive && s.Plan.IsActive && (s.PaidUntil >= now || s.TrialEndDate >= now));
                return T("Subscription summary", "ملخص الاشتراكات") + "\n" + T("Active: ", "نشطة: ") + await active.CountAsync() + "\n" + T("Expiring within 7 days: ", "تنتهي خلال سبعة أيام: ") + await active.CountAsync(s => (s.PaidUntil ?? s.TrialEndDate) <= now.AddDays(7));
            }
            subs = RoleName == "Technician" ? subs.Where(s => s.Technician != null && s.Technician.UserId == UserId) : subs.Where(s => s.ServiceCenter != null && s.ServiceCenter.UserId == UserId);
            var sub = await subs.Include(s => s.Plan).OrderByDescending(s => s.StartDate).FirstOrDefaultAsync();
            return sub == null ? T("No subscription found.", "لا يوجد اشتراك.") : T("Provider subscription", "اشتراك مقدم الخدمة") + "\n" + T("Plan: ", "الخطة: ") + sub.Plan.Name + "\n" + T("Status: ", "الحالة: ") + (sub.IsActive && sub.Plan.IsActive && (sub.PaidUntil ?? sub.TrialEndDate) >= DateTime.UtcNow ? T("Active", "نشط") : T("Expired or inactive", "منتهٍ أو غير نشط")) + "\n" + T("Expiry: ", "تاريخ الانتهاء: ") + (sub.PaidUntil ?? sub.TrialEndDate).ToString("yyyy-MM-dd");
        }
        if (Has("performance", "monthly report", "أداء", "تقرير شهري"))
        {
            var rows = await requests.Where(r => r.CreatedAt >= monthUtc).GroupBy(r => r.RequestStatus).Select(g => new {Status = g.Key, Count = g.Count()}).ToListAsync();
            var paid = RoleName == "Technician" ? await requests.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid" && r.Payment.PaidAt >= monthUtc).SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0 : 0;
            return T("Requests created this month", "الطلبات المنشأة هذا الشهر") + "\n" + T("Total: ", "المجموع: ") + rows.Sum(r => r.Count) + "\n" + string.Join("\n", rows.Select(r => Status(r.Status) + ": " + r.Count)) + (RoleName == "Technician" ? "\n" + T("Confirmed payments this month: ", "المدفوعات المؤكدة هذا الشهر: ") + paid.ToString("0.00") + T(" JOD", " دينار") : "");
        }
        if (Has("my requests", "طلبات الخدمة", "warranty requests", "طلبات الكفالة", "platform requests", "طلبات المنصة"))
        {
            if (Has("warranty requests", "طلبات الكفالة")) requests = requests.Where(r => r.WarrantyClaim != null);
            var rows = await requests.GroupBy(r => r.RequestStatus).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
            return T("Request summary", "ملخص الطلبات") + "\n" + T("Total: ", "المجموع: ") + rows.Sum(r => r.Count) + "\n" + string.Join("\n", rows.Select(r => Status(r.Status) + ": " + r.Count));
        }
        if (RoleName == "Technician" && (Has("earnings", "earn this month", "أرباح", "دخل")))
        {
            var HasMonth = Has("month", "شهر");
            var total = await requests.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid" && (!HasMonth || r.Payment.PaidAt >= monthUtc)).SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0;
            return T("Total confirmed service payments: ", "إجمالي مدفوعات الخدمات المؤكدة: ") + total.ToString("0.00") + T(" JOD", " دينار");
        }
        if (RoleName == "ServiceCenter" && (Has("my technicians", "available technicians", "فنيو المركز", "الفنيين المتاحين")))
        {
            var staff = db.Technicians.Where(t => t.ServiceCenter != null && t.ServiceCenter.UserId == UserId);
            return T("Total technicians: ", "عدد الفنيين: ") + await staff.CountAsync() + "\n" + T("Available: ", "المتاحون: ") + await staff.CountAsync(t => t.IsAvailable);
        }
        if (RoleName == "Admin" && (Has("platform users", "registered users", "مستخدمو المنصة")))
            return T("Registered accounts: ", "الحسابات المسجلة: ") + await db.Users.CountAsync();
        if (RoleName == "Admin" && (Has("pending verifications", "pending approvals", "طلبات التحقق")))
            return T("Service centers awaiting verification: ", "المراكز بانتظار التحقق: ") + await db.ServiceCenters.CountAsync(c => c.RequiresVerification && !c.IsApproved && !c.IsRejected) + "\n" + T("Companies awaiting verification: ", "الشركات بانتظار التحقق: ") + await db.Companies.CountAsync(c => c.RequiresVerification && !c.IsApproved && !c.IsRejected);
        if (Has("my reviews", "latest reviews", "تقييماتي", "التقييمات"))
        {
            var reviews = requests.Where(r => r.Review != null);
            var count = await reviews.CountAsync();
            var average = await reviews.AverageAsync(r => (double?)r.Review!.Rating);
            return T("Reviews: ", "عدد التقييمات: ") + count + "\n" + (average.HasValue ? T("Average: ", "المتوسط: ") + average.Value.ToString("0.0") + "/5" : T("No ratings yet.", "لا توجد تقييمات بعد."));
        }
        return null;
    }

    private async Task<string?> CompanyAnswerAsync(string question)
    {
        var q = question.Trim().ToLowerInvariant().TrimEnd('?', '؟', '.');
        bool Has(params string[] terms) => terms.Any(q.Contains);
        bool ar = System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;
        string T(string en, string arabic) => ar ? arabic : en;
        var id = await db.Companies.Where(c => c.UserId == UserId).Select(c => c.CompanyId).SingleAsync();
        var devices = db.Devices.AsNoTracking().Where(d => d.CompanyId == id);
        var requests = db.ServiceRequests.AsNoTracking().Where(r => r.Device.CompanyId == id);
        var today = JordanTime.Today;
        var month = new DateTime(today.Year, today.Month, 1).AddHours(-3);
        var paid = requests.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid");
        var rows = await devices.OrderBy(d => d.Name).ToListAsync();
        string Date(DateTime? d) => d?.ToString("yyyy-MM-dd") ?? T("Unknown", "غير معروف");
        string List(IEnumerable<string> items) { var a = items.Take(31).ToList(); return a.Count == 0 ? T("No matching records.", "لا توجد سجلات مطابقة.") : string.Join("\n", a.Take(30)) + (a.Count > 30 ? "\n" + T("More records on the details page.", "المزيد في صفحة التفاصيل.") : ""); }
        string Money(decimal value) => value.ToString("0.00") + T(" JOD", " دينار");
        if (Has("subscription", "اشتراك")) {
            var sub = await db.ProviderSubscriptions.Include(s => s.Plan).Where(s => s.CompanyId == id).OrderByDescending(s => s.StartDate).FirstOrDefaultAsync();
            return sub == null ? T("No subscription found.", "لا يوجد اشتراك.") : T("Company subscription", "اشتراك الشركة") + "\n" + T("Expiry: ", "الانتهاء: ") + Date(sub.PaidUntil ?? sub.TrialEndDate);
        }
        if (Has("warranty", "كفالة", "كفالات", "الكفالة")) {
            var expired = rows.Where(d => d.WarrantyEndDate < today).ToList();
            return T("Warranty overview", "ملخص الكفالات") + "\n" + T("Under warranty: ", "ضمن الكفالة: ") + rows.Count(d => d.WarrantyEndDate >= today) + "\n" + T("Expired: ", "منتهية: ") + expired.Count + "\n" + T("Unknown: ", "غير معروفة: ") + rows.Count(d => d.WarrantyEndDate == null) + "\n" + List((Has("under warranty", "ضمن الكفالة") ? rows.Where(d => d.WarrantyEndDate >= today) : expired).Select(d => d.Name + " — " + Date(d.WarrantyEndDate)));
        }
        if (Has("estimate", "عرض سعر", "عروض الأسعار", "الموافقة")) {
            var pending = await requests.Where(r => r.RequestStatus == "WaitingApproval" && r.Estimates.Any(e => e.Status == "Pending")).Select(r => new {r.ServiceRequestId, r.Device.Name}).ToListAsync();
            return T("Pending estimates", "عروض الأسعار المعلقة") + "\n" + List(pending.Select(r => $"HM-{r.ServiceRequestId} — {r.Name}"));
        }
        if (Has("invoice", "فاتورة", "فواتير")) {
            var invoices = await requests.Where(r => r.Invoice != null && (r.Payment == null || r.Payment.PaymentStatus != "Paid")).Select(r => new {r.ServiceRequestId, r.Device.Name, r.Invoice!.TotalAmount}).ToListAsync();
            return T("Unpaid invoices", "الفواتير غير المدفوعة") + "\n" + T("Total: ", "المجموع: ") + Money(invoices.Sum(r => r.TotalAmount)) + "\n" + List(invoices.Select(r => $"HM-{r.ServiceRequestId} — {r.Name} — {Money(r.TotalAmount)}"));
        }
        if (Has("monthly", "cost", "spend", "spent", "تقرير", "تكاليف", "مدفوعات")) {
            var total = await paid.Where(r => r.Payment!.PaidAt >= month && r.Payment.PaidAt < month.AddHours(3).AddMonths(1).AddHours(-3)).SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0;
            return T("Monthly maintenance summary", "ملخص الصيانة الشهري") + "\n" + T("Confirmed payments: ", "المدفوعات المؤكدة: ") + Money(total) + "\n" + T("Requests created: ", "الطلبات المنشأة: ") + await requests.CountAsync(r => r.CreatedAt >= month) + "\n" + T("Completed this month: ", "المكتملة هذا الشهر: ") + await requests.CountAsync(r => r.RequestStatus == "Completed" && r.CompletedAt >= month);
        }
        if (Has("maintenance", "صيانة")) {
            var due = rows.Select(d => new { Device = d, Months = d.MaintenanceInterval switch { "Every 3 months" => 3, "Every 6 months" => 6, "Every year" => 12, _ => 0 } }).Where(x => x.Months > 0 && (x.Device.LastServiceDate ?? x.Device.PurchaseDate).HasValue).Select(x => new {x.Device.Name, Due = (x.Device.LastServiceDate ?? x.Device.PurchaseDate)!.Value.AddMonths(x.Months)}).Where(x => x.Due.Date <= today).ToList();
            return T("Estimated maintenance due (last service or purchase date)", "الصيانة المستحقة تقديرياً حسب آخر صيانة أو الشراء") + "\n" + List(due.Select(d => d.Name + " — " + Date(d.Due)));
        }
        if (Has("request", "repair", "طلبات", "إصلاح")) {
            var active = await requests.Where(r => r.RequestStatus != "Completed" && r.RequestStatus != "Cancelled" && r.RequestStatus != "Rejected").Select(r => new {r.ServiceRequestId, r.Device.Name}).ToListAsync();
            return T("Active service requests", "طلبات الخدمة النشطة") + "\n" + T("Total: ", "المجموع: ") + active.Count + "\n" + List(active.Select(r => $"HM-{r.ServiceRequestId} — {r.Name}"));
        }
        var match = rows.Where(d => !string.IsNullOrWhiteSpace(d.Name) && q.Contains(d.Name.ToLowerInvariant())).ToList();
        if (match.Count > 0) return T("Device information", "معلومات الجهاز") + "\n" + List(match.Select(d => d.Name + " — " + d.ModelNumber + " — " + T("Warranty ends: ", "انتهاء الكفالة: ") + Date(d.WarrantyEndDate)));
        var locations = await db.CompanyLocations.Where(l => l.CompanyId == id).CountAsync();
        if (Has("location", "branch", "موقع", "فرع")) return T("Equipment by location", "الأجهزة حسب الموقع") + "\n" + T("Sites: ", "المواقع: ") + locations + "\n" + List(rows.GroupBy(d => d.Location ?? T("Unknown", "غير معروف")).Select(g => g.Key + ": " + g.Count()));
        if (Has("equipment", "devices", "أجهزة", "اجهزة")) return T("Equipment overview", "ملخص الأجهزة") + "\n" + T("Total: ", "المجموع: ") + rows.Count + "\n" + T("Purchase value: ", "قيمة الشراء: ") + Money(rows.Sum(d => d.PurchasePrice ?? 0)) + "\n" + List(rows.Select(d => d.Name));
        return null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? id)
    {
        if (!await CanUseAsync()) return StatusCode(403);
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

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NewChat()
    {
        if (!await CanUseAsync()) return StatusCode(403);
        var conversation = new AIConversation { UserId = UserId };
        conversation.Messages.Add(new AIMessage { Sender = "System", Content = Marker }); conversation.Messages.Add(new AIMessage { Sender = "System", Content = AiChatSession.GetMarker(HttpContext) });
        db.AIConversations.Add(conversation);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { id = conversation.AIConversationId, mode = WorkMode ? "work" : null });
    }

    [HttpPost("ask")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(int? id, string question, string? featureName, Microsoft.AspNetCore.Http.IFormFile? image)
    {
        if (!await CanUseAsync()) return StatusCode(403);
        if (string.IsNullOrWhiteSpace(question) || question.Length > 1200) { TempData["AiError"] = "Enter a question of up to 1200 characters."; return RedirectToAction(nameof(Index), new { id, mode = WorkMode ? "work" : null }); }
        var conversation = id.HasValue ? await Conversations().FirstOrDefaultAsync(c => c.AIConversationId == id) : null;
        if (id.HasValue && conversation == null) return NotFound();
        conversation ??= new AIConversation { UserId = UserId };
        var history = conversation.Messages.Where(m => m.Sender == "User" || m.Sender == "AI").OrderBy(m => m.AIMessageId).TakeLast(8).Select(m => new OllamaService.ChatMessage(m.Sender == "User" ? "user" : "assistant", m.Content)).ToList();
        history.Add(new("user", question.Trim()));
        if (!Enum.TryParse<AIFeature>(featureName ?? "BasicDiagnosis", out var feature) || !Enum.IsDefined(feature) || feature is AIFeature.MaintenanceHistoryAnalysis or AIFeature.RepairOrReplace) return BadRequest();
        if (WorkMode && (image != null || feature != AIFeature.GeneralQuestions)) return BadRequest();
        string? encodedImage = null;
        if (feature == AIFeature.ImageAnalysis)
        {
            if (image == null || image.Length <= 0 || image.Length > AiImageInput.MaxBytes) { TempData["AiError"] = "Choose a JPG or PNG image up to 4 MB."; return RedirectToAction(nameof(Index), new { id, mode = WorkMode ? "work" : null }); }
            using var buffer = new MemoryStream();
            await image.CopyToAsync(buffer);
            var bytes = buffer.ToArray();
            if (!AiImageInput.IsValidBytes(bytes)) { TempData["AiError"] = "Invalid image."; return RedirectToAction(nameof(Index), new { id, mode = WorkMode ? "work" : null }); }
            encodedImage = Convert.ToBase64String(bytes);
        }
        else if (image != null) return BadRequest();
        var workAnswer = image == null ? await WorkAnswerAsync(question) : null;
        if (WorkMode && workAnswer == null)
        {
            workAnswer = System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft
                ? "اختر أحد اختصارات إدارة العمل أو افتح مساعد الذكاء الاصطناعي للأسئلة الفنية."
                : "Choose a work shortcut, or open the AI assistant for technical questions.";
        }
        var usage = workAnswer != null || RoleName == "Admin" ? (Allowed: true, Reason: "AdminAccess", UsageId: 0L) : await subscriptions.TryUseAsync(UserId, feature);
        if (!usage.Allowed)
        {
            TempData["AiError"] = usage.Reason == "PremiumRequired" ? "This feature requires Premium." : "Daily AI message limit reached.";
            return RedirectToAction(nameof(Index), new { id, mode = WorkMode ? "work" : null });
        }
        string answer;
        try { answer = workAnswer ?? (feature == AIFeature.ImageAnalysis ? await ollama.AskImageAsync(prompts.GetPrompt(RoleName) + " " + AiImageInput.Instructions, question, encodedImage!) : await ollama.AskAsync(prompts.GetPrompt(RoleName) + "\n" + AiFeatureInstructions.For(feature) + "\nDo not claim access to service records or warranty decisions. Ask for appliance details if needed. Do not provide hazardous repair instructions.", history)); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) { TempData["AiError"] = "AI unavailable. Check that Ollama is running."; return RedirectToAction(nameof(Index), new { id, mode = WorkMode ? "work" : null }); }
        if (string.IsNullOrWhiteSpace(answer)) { TempData["AiError"] = "No answer received. Try again."; return RedirectToAction(nameof(Index), new { id, mode = WorkMode ? "work" : null }); }
        if (conversation.AIConversationId == 0) { conversation.Messages.Add(new AIMessage { Sender = "System", Content = Marker }); conversation.Messages.Add(new AIMessage { Sender = "System", Content = AiChatSession.GetMarker(HttpContext) }); db.AIConversations.Add(conversation); }
        conversation.Messages.Add(new AIMessage { Sender = "User", Content = question.Trim() });
        conversation.Messages.Add(new AIMessage { Sender = workAnswer != null ? "Work" : "AI", Content = answer });
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { id = conversation.AIConversationId, mode = WorkMode ? "work" : null });
    }
}
