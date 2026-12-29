using HomeMindOrange1.Areas.Individual.Controllers;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class NotificationsController : TechnicianControllerBase
{
    private readonly ApplicationDbContext _context;

    public NotificationsController(ApplicationDbContext context, Microsoft.AspNetCore.Identity.SignInManager<HomeMindOrange1.Models.ApplicationUser> signInManager) : base(context, signInManager)
    {
        _context = context;
    }

    [HttpGet("technician-notifications")]
    public async Task<IActionResult> Notifications(bool archive = false, string? read = null, int pageNumber = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var cutoff = DateTime.UtcNow.AddDays(-30);
        var inbox = _context.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        var scope = archive ? inbox.Where(n => n.IsRead && n.CreatedAt < cutoff)
            : inbox.Where(n => !n.IsRead || n.CreatedAt >= cutoff);
        ViewData["Archive"] = archive;
        ViewData["ReadFilter"] = read;
        ViewData["Unread"] = await inbox.CountAsync(n => !n.IsRead);
        if (read == "unread") scope = scope.Where(n => !n.IsRead);
        if (read == "read") scope = scope.Where(n => n.IsRead);
        var paged = await IndividualPaging.Apply(scope.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.NotificationId), ViewData, pageNumber);
        var notifications = await paged.ToListAsync();
        return View(notifications);
    }

    [HttpPost("technician-notifications/read-all")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var notifications = await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        foreach (var notification in notifications)
            notification.IsRead = true;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Notifications));
    }

    [HttpPost("technician-notifications/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id, bool open = false, bool archive = false, string? read = null, int pageNumber = 1)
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
        return RedirectToAction(nameof(Notifications), new { archive, read, pageNumber });
    }
}
