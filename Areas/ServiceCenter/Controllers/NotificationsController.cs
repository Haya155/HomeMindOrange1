using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers;

[Area("ServiceCenter")]
[Authorize(Roles = "ServiceCenter")]
public class NotificationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public NotificationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("service-center-notifications")]
    public async Task<IActionResult> Notifications()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var notifications = await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt).ToListAsync();
        return View(notifications);
    }

    [HttpPost("service-center-notifications/read-all")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var notifications = await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        foreach (var notification in notifications)
            notification.IsRead = true;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Notifications));
    }

    [HttpPost("service-center-notifications/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id, bool open = false)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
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
