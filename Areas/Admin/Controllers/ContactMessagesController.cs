using System.ComponentModel.DataAnnotations;
using System.Net;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ContactMessagesController(ApplicationDbContext db) : Controller
{
    private const int PageSize = 10;

    [HttpGet("admin-contact-messages", Name = "AdminContactInbox")]
    public async Task<IActionResult> Index(string? search, string? filter, int pageNumber = 1)
    {
        search = CleanSearch(search);
        filter = CleanFilter(filter);
        var query = db.ContactMessages.AsNoTracking();
        ViewBag.UnreadContactMessages = await query.CountAsync(x => !x.IsRead);
        ViewBag.TotalMessages = await query.CountAsync();

        if (search.Length > 0)
            query = query.Where(x => x.FullName.Contains(search) ||
                x.Email.Contains(search) || x.Subject.Contains(search));
        if (filter == "unread") query = query.Where(x => !x.IsRead);
        else if (filter == "read") query = query.Where(x => x.IsRead);

        var matches = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(matches / (double)PageSize));
        pageNumber = Math.Clamp(pageNumber, 1, pages);
        SetNavigation(search, filter, pageNumber);
        ViewBag.Matches = matches;
        ViewBag.Pages = pages;
        return View(await query.OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.ContactMessageId)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize).ToListAsync());
    }

    // Opening from the inbox is an explicit, anti-forgery protected write.
    [HttpPost("admin-contact-messages/{id:int}/open", Name = "AdminContactMessageOpen"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int id, string? search, string? filter, [FromServices] AuditLogService audit, int pageNumber = 1)
    {
        var item = await db.ContactMessages.FindAsync(id);
        if (item == null) return NotFound();
        if (!item.IsRead)
        {
            item.IsRead = true;
            audit.Stage(User, "ContactMessageOpened", "ContactMessage", id, "Contact message marked as read.", new { IsRead = false }, new { IsRead = true });
            await db.SaveChangesAsync();
        }
        return RedirectToRoute("AdminContactMessageDetails", new { id, search = CleanSearch(search), filter = CleanFilter(filter), pageNumber = Math.Max(1, pageNumber) });
    }

    [HttpGet("admin-contact-messages/{id:int}", Name = "AdminContactMessageDetails")]
    public async Task<IActionResult> Details(int id, string? search, string? filter, int pageNumber = 1)
    {
        var item = await db.ContactMessages.AsNoTracking().SingleOrDefaultAsync(x => x.ContactMessageId == id);
        if (item == null) return NotFound();
        // Do not mark messages as read on a GET (e.g. browser prefetch).
        // The inbox opens details through the protected POST above.
        if (!item.IsRead)
            return RedirectToRoute("AdminContactInbox", new { search = CleanSearch(search), filter = CleanFilter(filter), pageNumber = Math.Max(1, pageNumber) });
        var history = await LoadReplyHistoryAsync(id);
        SetNavigation(search, filter, pageNumber);
        if (Guid.TryParse(TempData[$"ContactReplyRetryId:{id}"] as string, out var retryId))
        {
            var failed = history.FirstOrDefault(x => x.ContactMessageReplyId == retryId && x.FailedAt.HasValue && !x.SentAt.HasValue);
            ViewBag.ReplyText = failed?.Body;
        }
        return View(item);
    }

    [HttpPost("admin-contact-messages/{id:int}/reply", Name = "AdminContactMessageReply"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, Guid? replyId, string? reply, string? search, string? filter, int pageNumber,
        [FromServices] IEmailService emailService, [FromServices] ILogger<ContactMessagesController> logger, [FromServices] AuditLogService audit)
    {
        var item = await db.ContactMessages.AsNoTracking().SingleOrDefaultAsync(x => x.ContactMessageId == id);
        if (item == null) return NotFound();
        if (!item.IsRead) return RedirectToRoute("AdminContactInbox");

        SetNavigation(search, filter, pageNumber);
        await LoadReplyHistoryAsync(id);
        reply = reply?.Trim();
        ViewBag.ReplyText = reply;

        if (string.IsNullOrWhiteSpace(reply) || reply.Length > 2000)
        {
            ViewBag.ReplyError = "invalid";
            return View(nameof(Details), item);
        }
        if (!replyId.HasValue || replyId.Value == Guid.Empty)
        {
            ViewBag.ReplyError = "expired";
            return View(nameof(Details), item);
        }

        // Use only the stored sender address, never an address submitted by the form.
        if (!new EmailAddressAttribute().IsValid(item.Email) ||
            item.Email.Contains('\r') || item.Email.Contains('\n'))
        {
            ViewBag.ReplyError = "address";
            return View(nameof(Details), item);
        }

        // Reposting the same form must not send the email again.
        if (await db.ContactMessageReplies.AsNoTracking().AnyAsync(x => x.ContactMessageReplyId == replyId.Value))
        {
            TempData[$"ContactReplyFeedback:{id}"] = "duplicate";
            return RedirectToRoute("AdminContactMessageDetails", new { id, search = CleanSearch(search), filter = CleanFilter(filter), pageNumber = Math.Max(1, pageNumber) });
        }

        // Persist the attempt before calling SMTP. The primary key also protects
        // simultaneous posts of the same reply form.
        var record = new ContactMessageReply
        {
            ContactMessageReplyId = replyId.Value,
            ContactMessageId = id,
            Body = reply,
            CreatedAt = DateTime.UtcNow
        };
        db.ContactMessageReplies.Add(record);
        audit.Stage(User, "ContactReplyRecorded", "ContactMessage", id, "Reply attempt recorded; delivery not yet confirmed.", newValues: new { ReplyId = record.ContactMessageReplyId });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not record a reply for contact message {MessageId}; no email sent by this request.", id);
            db.Entry(record).State = EntityState.Detached;
            ViewBag.ReplyError = "storage";
            return View(nameof(Details), item);
        }

        var subject = "Re: " + item.Subject.Replace("\r", " ").Replace("\n", " ");
        var body = "<p>" + WebUtility.HtmlEncode(reply).Replace("\r\n", "\n").Replace("\n", "<br />") + "</p>";
        bool sent = false;
        try
        {
            sent = await emailService.SendAsync(item.Email, subject, body);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Email reply could not be confirmed for contact message {MessageId}.", id);
        }

        // SentAt means the email service reported success; it is not a read receipt.
        if (sent) record.SentAt = DateTime.UtcNow;
        else record.FailedAt = DateTime.UtcNow;
        audit.Stage(User, sent ? "ContactReplySent" : "ContactReplyNotConfirmed", "ContactMessage", id,
            sent ? "Email service reported success; not a read receipt." : "Email service did not confirm sending.",
            newValues: new { ReplyId = record.ContactMessageReplyId, record.SentAt, record.FailedAt }, success: sent);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Could not save the email outcome for contact reply {ReplyId}.", record.ContactMessageReplyId);
            TempData[$"ContactReplyFeedback:{id}"] = "outcome";
            return RedirectToRoute("AdminContactMessageDetails", new { id, search = CleanSearch(search), filter = CleanFilter(filter), pageNumber = Math.Max(1, pageNumber) });
        }

        TempData[$"ContactReplyFeedback:{id}"] = sent ? "sent" : "send";
        if (!sent)
            TempData[$"ContactReplyRetryId:{id}"] = record.ContactMessageReplyId.ToString();
        return RedirectToRoute("AdminContactMessageDetails", new { id, search = CleanSearch(search), filter = CleanFilter(filter), pageNumber = Math.Max(1, pageNumber) });
    }

    private async Task<List<ContactMessageReply>> LoadReplyHistoryAsync(int contactMessageId)
    {
        var history = await db.ContactMessageReplies.AsNoTracking()
            .Where(x => x.ContactMessageId == contactMessageId)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.ContactMessageReplyId)
            .ToListAsync();
        ViewBag.ReplyHistory = history;
        ViewBag.ReplyId = Guid.NewGuid();
        return history;
    }

    private void SetNavigation(string? search, string? filter, int pageNumber)
    {
        ViewBag.Search = CleanSearch(search);
        ViewBag.Filter = CleanFilter(filter);
        ViewBag.PageNumber = Math.Max(1, pageNumber);
    }

    private static string CleanSearch(string? search)
    {
        var value = search?.Trim() ?? string.Empty;
        return value.Length > 254 ? value[..254] : value;
    }

    private static string CleanFilter(string? filter) => filter is "read" or "unread" ? filter : "";
}
