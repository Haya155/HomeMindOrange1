using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class SubscriptionsController : Controller
{
    private readonly ApplicationDbContext _db;

    public SubscriptionsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("admin-subscriptions")]
    public async Task<IActionResult> Subscriptions(string? search, string? type, string? status)
    {
        ViewBag.Plans = await _db.ProviderPlans.Where(p => p.ProviderType == "Technician" || p.ProviderType == "ServiceCenter" || p.ProviderType == "Company").ToListAsync();
        var subscriptions = await _db.ProviderSubscriptions
            .Include(s => s.Plan)
            .Include(s => s.Payments)
            .Include(s => s.Technician).ThenInclude(t => t!.User)
            .Include(s => s.ServiceCenter)
            .Include(s => s.Company)
            .OrderByDescending(s => s.StartDate).ToListAsync();
        var rows = new List<AdminSubscriptionViewModel>();
        foreach (var subscription in subscriptions)
        {
            var row = new AdminSubscriptionViewModel();
            row.Subscription = subscription;
            row.Name = GetName(subscription);
            row.Status = GetStatus(subscription);
            row.EndDate = subscription.TrialEndDate;
            if (subscription.PaidUntil.HasValue && subscription.PaidUntil.Value > row.EndDate)
                row.EndDate = subscription.PaidUntil.Value;
            rows.Add(row);
        }
        ViewBag.Total = rows.Count;
        ViewBag.Trials = rows.Count(r => r.Status == "Trial");
        ViewBag.Active = rows.Count(r => r.Status == "Active");
        ViewBag.Expired = rows.Count(r => r.Status == "Expired");
        ViewBag.Inactive = rows.Count(r => r.Status == "Inactive");
        if (!string.IsNullOrWhiteSpace(search))
            rows = rows.Where(r => r.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrEmpty(type))
            rows = rows.Where(r => r.Subscription.Plan.ProviderType == type).ToList();
        if (!string.IsNullOrEmpty(status))
            rows = rows.Where(r => r.Status == status).ToList();
        ViewBag.Search = search;
        ViewBag.Type = type;
        ViewBag.Status = status;
        return View(rows);
    }

    private string GetName(ProviderSubscription subscription)
    {
        if (subscription.Company != null) return subscription.Company.Name;
        if (subscription.ServiceCenter != null) return subscription.ServiceCenter.Name;
        if (subscription.Technician?.User != null) return subscription.Technician.User.FullName;
        return "Unknown account";
    }

    private string GetStatus(ProviderSubscription subscription)
    {
        var now = DateTime.UtcNow;
        if (!subscription.IsActive || !subscription.Plan.IsActive) return "Inactive";
        if (subscription.PaidUntil.HasValue && subscription.PaidUntil.Value >= now) return "Active";
        if (subscription.TrialEndDate >= now) return "Trial";
        return "Expired";
    }

    [HttpPost("admin-subscriptions/price")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePrice(int id, decimal price, int trialDays)
    {
        if (!ModelState.IsValid || trialDays < 0 || trialDays > 365 || price <= 0 || price > 100000 || decimal.Round(price, 2) != price)
        {
            TempData["PriceMessage"] = "Invalid price.";
            return RedirectToAction(nameof(Subscriptions));
        }
        var plan = await _db.ProviderPlans.FindAsync(id);
        if (plan == null) return NotFound();
        if (plan.ProviderType != "Technician" && plan.ProviderType != "ServiceCenter" && plan.ProviderType != "Company") return BadRequest();
        plan.MonthlyPrice = price;
        plan.TrialDays = trialDays;
        await _db.SaveChangesAsync();
        TempData["PriceMessage"] = "Plan updated successfully.";
        return RedirectToAction(nameof(Subscriptions));
    }
    [HttpPost("admin-subscriptions/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, bool active)
    {
        var subscription = await _db.ProviderSubscriptions.Include(s => s.Plan).FirstOrDefaultAsync(s => s.ProviderSubscriptionId == id);
        if (subscription == null) return NotFound();
        if (active && (!subscription.Plan.IsActive || (subscription.TrialEndDate < DateTime.UtcNow && !(subscription.PaidUntil >= DateTime.UtcNow))))
        {
            TempData["PriceMessage"] = "Extend the subscription before reactivating it.";
            return RedirectToAction(nameof(Subscriptions));
        }
        subscription.IsActive = active;
        await _db.SaveChangesAsync();
        TempData["PriceMessage"] = "Subscription status updated.";
        return RedirectToAction(nameof(Subscriptions));
    }

    [HttpPost("admin-subscriptions/extend")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Extend(int id, int days)
    {
        if (!ModelState.IsValid || days < 1 || days > 365) return BadRequest();
        var subscription = await _db.ProviderSubscriptions.FindAsync(id);
        if (subscription == null) return NotFound();
        var end = subscription.TrialEndDate;
        if (subscription.PaidUntil.HasValue && subscription.PaidUntil.Value > end)
            end = subscription.PaidUntil.Value;
        if (end < DateTime.UtcNow) end = DateTime.UtcNow;
        subscription.TrialEndDate = end.AddDays(days);
        await _db.SaveChangesAsync();
        TempData["PriceMessage"] = "Complimentary access extended. No payment recorded.";
        return RedirectToAction(nameof(Subscriptions));
    }
}
