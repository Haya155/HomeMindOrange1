using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Authorize(Roles = "Admin,Technician,ServiceCenter")]
[Route("provider-ai-assistant")]
public class ProviderAiController(ApplicationDbContext db, OllamaService ollama, AiPromptService prompts, AISubscriptionService subscriptions) : Controller
{
    private string RoleName => User.IsInRole("Admin") ? "Admin" : User.IsInRole("Technician") ? "Technician" : "ServiceCenter";
    private string Marker => "Workspace:" + RoleName;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> CanUseAsync()
    {
        var now = DateTime.UtcNow;
        if (string.IsNullOrEmpty(UserId)) return false;
        if (RoleName == "Admin") return true;
        if (RoleName == "Technician")
            return await db.ProviderSubscriptions.AnyAsync(s => s.Technician != null && s.Technician.UserId == UserId && s.Technician.IsApproved && !s.Technician.IsRejected && s.IsActive && s.Plan.IsActive && (s.TrialEndDate >= now || s.PaidUntil >= now));
        return await db.ProviderSubscriptions.AnyAsync(s => s.ServiceCenter != null && s.ServiceCenter.UserId == UserId && s.IsActive && s.Plan.IsActive && (s.TrialEndDate >= now || s.PaidUntil >= now));
    }

    private IQueryable<AIConversation> Conversations()
    {
        var sessionMarker = AiChatSession.GetMarker(HttpContext);
        var workspace = Marker;
        return db.AIConversations.Include(c => c.Messages).Where(c => c.UserId == UserId && c.Messages.Any(m => m.Sender == "System" && m.Content == workspace) && c.Messages.Any(m => m.Sender == "System" && m.Content == sessionMarker));
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? id)
    {
        if (!await CanUseAsync()) return StatusCode(403);
        var conversation = id.HasValue ? await Conversations().FirstOrDefaultAsync(c => c.AIConversationId == id) : await Conversations().OrderByDescending(c => c.AIConversationId).FirstOrDefaultAsync();
        if (id.HasValue && conversation == null) return NotFound();
        ViewBag.RoleName = RoleName;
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
        return RedirectToAction(nameof(Index), new { id = conversation.AIConversationId });
    }

    [HttpPost("ask")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(int? id, string question, string? featureName, Microsoft.AspNetCore.Http.IFormFile? image)
    {
        if (!await CanUseAsync()) return StatusCode(403);
        if (string.IsNullOrWhiteSpace(question) || question.Length > 1200) { TempData["AiError"] = "Enter a question of up to 1200 characters."; return RedirectToAction(nameof(Index), new { id }); }
        var conversation = id.HasValue ? await Conversations().FirstOrDefaultAsync(c => c.AIConversationId == id) : null;
        if (id.HasValue && conversation == null) return NotFound();
        conversation ??= new AIConversation { UserId = UserId };
        var history = conversation.Messages.Where(m => m.Sender == "User" || m.Sender == "AI").OrderBy(m => m.AIMessageId).TakeLast(8).Select(m => new OllamaService.ChatMessage(m.Sender == "User" ? "user" : "assistant", m.Content)).ToList();
        history.Add(new("user", question.Trim()));
        if (!Enum.TryParse<AIFeature>(featureName ?? "BasicDiagnosis", out var feature) || !Enum.IsDefined(feature) || feature is AIFeature.MaintenanceHistoryAnalysis or AIFeature.RepairOrReplace) return BadRequest();
        string? encodedImage = null;
        if (feature == AIFeature.ImageAnalysis)
        {
            if (image == null || image.Length <= 0 || image.Length > AiImageInput.MaxBytes) { TempData["AiError"] = "Choose a JPG or PNG image up to 4 MB."; return RedirectToAction(nameof(Index), new { id }); }
            using var buffer = new MemoryStream();
            await image.CopyToAsync(buffer);
            var bytes = buffer.ToArray();
            if (!AiImageInput.IsValidBytes(bytes)) { TempData["AiError"] = "Invalid image."; return RedirectToAction(nameof(Index), new { id }); }
            encodedImage = Convert.ToBase64String(bytes);
        }
        else if (image != null) return BadRequest();
        var usage = RoleName == "Admin" ? (Allowed: true, Reason: "AdminAccess", UsageId: 0L) : await subscriptions.TryUseAsync(UserId, feature);
        if (!usage.Allowed)
        {
            TempData["AiError"] = usage.Reason == "PremiumRequired" ? "This feature requires Premium." : "Daily AI message limit reached.";
            return RedirectToAction(nameof(Index), new { id });
        }
        string answer;
        try { answer = feature == AIFeature.ImageAnalysis ? await ollama.AskImageAsync(prompts.GetPrompt(RoleName) + " " + AiImageInput.Instructions, question, encodedImage!) : await ollama.AskAsync(prompts.GetPrompt(RoleName) + "\n" + AiFeatureInstructions.For(feature) + "\nDo not claim access to service records or warranty decisions. Ask for appliance details if needed. Do not provide hazardous repair instructions.", history); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) { TempData["AiError"] = "AI unavailable. Check that Ollama is running."; return RedirectToAction(nameof(Index), new { id }); }
        if (string.IsNullOrWhiteSpace(answer)) { TempData["AiError"] = "No answer received. Try again."; return RedirectToAction(nameof(Index), new { id }); }
        if (conversation.AIConversationId == 0) { conversation.Messages.Add(new AIMessage { Sender = "System", Content = Marker }); conversation.Messages.Add(new AIMessage { Sender = "System", Content = AiChatSession.GetMarker(HttpContext) }); db.AIConversations.Add(conversation); }
        conversation.Messages.Add(new AIMessage { Sender = "User", Content = question.Trim() });
        conversation.Messages.Add(new AIMessage { Sender = "AI", Content = answer });
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { id = conversation.AIConversationId });
    }
}
