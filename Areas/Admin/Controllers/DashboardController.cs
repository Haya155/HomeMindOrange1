using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("admin-dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var now = DateTime.UtcNow;
        var month = new DateTime(now.Year, now.Month, 1);
        ViewBag.ApprovedCenters = await _context.ServiceCenters.CountAsync(c => c.IsApproved && !c.IsRejected);
        ViewBag.PendingCenters = await _context.ServiceCenters.CountAsync(c => !c.IsApproved && !c.IsRejected);
        ViewBag.ActiveSubscriptions = await _context.ProviderSubscriptions.CountAsync(s => s.IsActive && s.Plan.IsActive && (s.TrialEndDate >= now || s.PaidUntil >= now));
        ViewBag.SubscriptionRevenue = await _context.SubscriptionPayments.Where(p => p.PaymentStatus == "Paid" && p.PaidAt >= month && p.PaidAt < month.AddMonths(1)).SumAsync(p => p.Amount);
        ViewBag.AiRevenue = await _context.SubscriptionTransactions.Where(t => t.Kind == "AI" && t.State == "Completed" && t.CreatedAt >= month && t.CreatedAt < month.AddMonths(1)).SumAsync(t => t.Amount);
        ViewBag.SubscriptionRevenue = (decimal)ViewBag.SubscriptionRevenue + (decimal)ViewBag.AiRevenue;
        ViewBag.ActiveAiSubscriptions = await _context.AISubscriptions.CountAsync(s => s.PaidUntil > now);
        ViewBag.ServicePayments = await _context.Payments.Where(p => p.PaymentStatus == "Paid" && p.PaidAt >= month && p.PaidAt < month.AddMonths(1)).SumAsync(p => p.Amount);
        ViewBag.Users = await _context.Users.CountAsync();
        ViewBag.Technicians = await _context.Technicians.CountAsync(t => t.TechnicianType == "Independent" && t.IsApproved && !t.IsRejected);
        ViewBag.Companies = await _context.Companies.CountAsync();
        ViewBag.Services = await _context.ServiceRequests.CountAsync(r => r.CreatedAt >= month && r.CreatedAt < month.AddMonths(1));
        ViewBag.PendingTechnicians = await _context.Technicians.CountAsync(t => t.TechnicianType == "Independent" && !t.IsApproved && !t.IsRejected);
        ViewBag.PendingRequests = await _context.ServiceRequests.CountAsync(r => r.RequestStatus == "Pending");
        ViewBag.UnreadContactMessages = await _context.ContactMessages.CountAsync(m => !m.IsRead);
        var requests = await _context.ServiceRequests.AsNoTracking().Include(r => r.User).OrderByDescending(r => r.CreatedAt).Take(5).ToListAsync();
        return View(requests);
    }
}
