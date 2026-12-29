using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers;

[Area("Company")]
[Authorize(Roles = "CompanyAdmin")]
public class NotificationsController : CompanyControllerBase
{
    private readonly ApplicationDbContext _context;

    public NotificationsController(ApplicationDbContext context) : base(context)
    {
        _context = context;
    }

    [HttpGet("company-notifications")]
    public async Task<IActionResult> Notifications(bool archive = false, string? read = null, int pageNumber = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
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
        var paged = await CompanyPaging.Apply(scope.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.NotificationId), ViewData, pageNumber);
        var notifications = await paged.ToListAsync();
        var companyId = await _context.Companies.Where(c => c.UserId == userId).Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
        if (!companyId.HasValue) return Forbid();
        ViewBag.BudgetAlerts = (await CompanyInsights.Load(_context, companyId.Value)).Branches
            .Where(b => b.Budget.HasValue && (b.Paid > b.Budget.Value || (b.Budget.Value > 0 && b.Paid >= b.Budget.Value * 0.8m))).ToList();
        return View(notifications);
    }

    [HttpPost("company-notifications/read-all")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await _context.Notifications.Where(n => n.UserId == userId && !n.IsRead).ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return RedirectToAction(nameof(Notifications));
    }

    [HttpPost("company-notifications/read")]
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
