using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Individual.Controllers;

[Area("Individual")]
[Authorize(Roles = "Individual")]
public class NotificationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public NotificationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(bool archive = false, string? read = null, int pageNumber = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var cutoff = DateTime.UtcNow.AddDays(-30);
        var inbox = _context.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        var scope = archive ? inbox.Where(n => n.IsRead && n.CreatedAt < cutoff)
            : inbox.Where(n => !n.IsRead || n.CreatedAt >= cutoff);
        ViewBag.Archive = archive;
        ViewBag.ReadFilter = read;
        ViewBag.Unread = await scope.CountAsync(n => !n.IsRead);
        ViewBag.Read = await scope.CountAsync(n => n.IsRead);
        ViewBag.Total = await scope.CountAsync();
        if (read == "unread") scope = scope.Where(n => !n.IsRead);
        if (read == "read") scope = scope.Where(n => n.IsRead);
        var paged = await IndividualPaging.Apply(scope.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.NotificationId), ViewData, pageNumber);
        var notifications = await paged.ToListAsync();
        return View(notifications);
    }

    [HttpPost("notifications/read-all")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        await _context.Notifications.Where(n => n.UserId == userId && !n.IsRead).ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return RedirectToAction(nameof(Notifications));
    }

    [HttpPost("notifications/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id, bool open = false)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == id && n.UserId == userId);
        if (notification == null) return NotFound();
        notification.IsRead = true;
        await _context.SaveChangesAsync();
        if (open && Url.IsLocalUrl(notification.TargetUrl))
            return LocalRedirect(notification.TargetUrl!);
        return RedirectToAction(nameof(Notifications));
    }
}
