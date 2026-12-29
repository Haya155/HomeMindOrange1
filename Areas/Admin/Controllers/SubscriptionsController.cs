using HomeMindOrange1.Areas.Admin.Infrastructure;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.ViewModels;
using HomeMindOrange1.Services;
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
    public async Task<IActionResult> Subscriptions(string? search, string? type, string? status, int pageNumber = 1)
    {
        var now = DateTime.UtcNow;
        ViewBag.Plans = await _db.ProviderPlans.Where(p => p.ProviderType == "Technician" || p.ProviderType == "ServiceCenter" || p.ProviderType == "Company").ToListAsync();
        ViewBag.AiPlan = await _db.AIPlans.AsNoTracking().SingleOrDefaultAsync(p => p.IsPremium);
        var all = _db.ProviderSubscriptions.AsNoTracking();
        var ai = _db.AISubscriptions.AsNoTracking();
        ViewBag.Total = await all.CountAsync();
        ViewBag.Trials = await all.CountAsync(s => s.IsActive && s.Plan.IsActive && (s.PaidUntil == null || s.PaidUntil < now) && s.TrialEndDate >= now);
        ViewBag.Active = await all.CountAsync(s => s.IsActive && s.Plan.IsActive && s.PaidUntil >= now);
        ViewBag.Expired = await all.CountAsync(s => s.IsActive && s.Plan.IsActive && (s.PaidUntil == null || s.PaidUntil < now) && s.TrialEndDate < now);
        ViewBag.Inactive = await all.CountAsync(s => !s.IsActive || !s.Plan.IsActive);
        ViewBag.AiActive = await ai.CountAsync(s => s.PaidUntil > now);
        ViewBag.AiTrial = await ai.CountAsync(s => (s.PaidUntil == null || s.PaidUntil <= now) && s.TrialEndDate > now);
        ViewBag.Search = search;
        ViewBag.Type = type;
        ViewBag.Status = status;
        var rows = new List<AdminSubscriptionViewModel>();
        ViewBag.AiSubscriptions = new List<AISubscription>();
        if (type == "AI")
        {
            if (!string.IsNullOrWhiteSpace(search))
            {
                var q = search.Trim().ToUpper();
                ai = ai.Where(s => s.User.FullName.ToUpper().Contains(q) || (s.User.Email ?? "").ToUpper().Contains(q) || _db.Companies.Any(c => c.UserId == s.UserId && c.Name.ToUpper().Contains(q)));
            }
            if (status == "Active") ai = ai.Where(s => s.PaidUntil > now);
            else if (status == "Trial") ai = ai.Where(s => (s.PaidUntil == null || s.PaidUntil <= now) && s.TrialEndDate > now);
            else if (status == "Expired" || status == "Free") ai = ai.Where(s => (s.PaidUntil == null || s.PaidUntil <= now) && s.TrialEndDate <= now);
            else if (status == "Inactive") ai = ai.Where(s => false);
            var pg = await this.PageAsync(ai.OrderByDescending(s => s.StartDate).ThenByDescending(s => s.AISubscriptionId), pageNumber);
            var aiRows = await pg.Include(s => s.User).Include(s => s.Plan).ToListAsync();
            var ids = aiRows.Select(s => s.UserId).ToArray();
            ViewBag.AiCompanies = await _db.Companies.AsNoTracking().Where(c => ids.Contains(c.UserId)).GroupBy(c => c.UserId).Select(g => new { UserId = g.Key, Name = g.Min(c => c.Name) }).ToDictionaryAsync(c => c.UserId, c => c.Name);
            ViewBag.AiSubscriptions = aiRows;
            return View(rows);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToUpper();
            all = all.Where(s => (s.Company != null && s.Company.Name.ToUpper().Contains(q)) ||
                (s.ServiceCenter != null && s.ServiceCenter.Name.ToUpper().Contains(q)) ||
                (s.Technician != null && s.Technician.User != null && s.Technician.User.FullName.ToUpper().Contains(q)));
        }
        if (!string.IsNullOrEmpty(type)) all = all.Where(s => s.Plan.ProviderType == type);
        if (status == "Active") all = all.Where(s => s.IsActive && s.Plan.IsActive && s.PaidUntil >= now);
        else if (status == "Trial") all = all.Where(s => s.IsActive && s.Plan.IsActive && (s.PaidUntil == null || s.PaidUntil < now) && s.TrialEndDate >= now);
        else if (status == "Expired") all = all.Where(s => s.IsActive && s.Plan.IsActive && (s.PaidUntil == null || s.PaidUntil < now) && s.TrialEndDate < now);
        else if (status == "Inactive") all = all.Where(s => !s.IsActive || !s.Plan.IsActive);
        var paged = await this.PageAsync(all.OrderByDescending(s => s.StartDate).ThenByDescending(s => s.ProviderSubscriptionId), pageNumber);
        var subscriptions = await paged.Include(s => s.Plan).Include(s => s.Payments)
            .Include(s => s.Technician).ThenInclude(t => t!.User).Include(s => s.ServiceCenter).Include(s => s.Company).ToListAsync();
        foreach (var subscription in subscriptions)
        {
            var end = subscription.TrialEndDate;
            if (subscription.PaidUntil.HasValue && subscription.PaidUntil.Value > end) end = subscription.PaidUntil.Value;
            rows.Add(new AdminSubscriptionViewModel { Subscription = subscription, Name = GetName(subscription), Status = GetStatus(subscription), EndDate = end });
        }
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
    public async Task<IActionResult> UpdatePrice(int id, decimal price, int trialDays, [FromServices] AuditLogService audit)
    {
        if (!ModelState.IsValid || trialDays < 0 || trialDays > 365 || price <= 0 || price > 100000 || decimal.Round(price, 2) != price)
        {
            TempData["PriceMessage"] = "Invalid price.";
            return RedirectToAction(nameof(Subscriptions));
        }
        var plan = await _db.ProviderPlans.FindAsync(id);
        if (plan == null) return NotFound();
        if (plan.ProviderType != "Technician" && plan.ProviderType != "ServiceCenter" && plan.ProviderType != "Company") return BadRequest();
        var before = new { plan.MonthlyPrice, plan.TrialDays };
        plan.MonthlyPrice = price;
        plan.TrialDays = trialDays;
        audit.Stage(User, "PlanUpdated", "ProviderPlan", id, "Plan price and trial settings saved.", before, new { plan.MonthlyPrice, plan.TrialDays });
        await _db.SaveChangesAsync();
        TempData["PriceMessage"] = "Plan updated successfully.";
        return RedirectToAction(nameof(Subscriptions));
    }
    [HttpPost("admin-subscriptions/ai-plan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAiPlan(decimal price, int trialDays, [FromServices] AuditLogService audit)
    {
        if (!ModelState.IsValid || trialDays < 0 || trialDays > 365 || price <= 0 || price > 100000 || decimal.Round(price, 2) != price)
            return BadRequest("Invalid AI plan price or trial days.");
        var plan = await _db.AIPlans.SingleOrDefaultAsync(p => p.IsPremium);
        if (plan == null) return NotFound();
        var before = new { plan.MonthlyPrice, plan.TrialDays };
        plan.MonthlyPrice = price;
        plan.TrialDays = trialDays;
        audit.Stage(User, "AIPlanUpdated", "AIPlan", plan.AIPlanId, "AI price and future trial settings saved.", before, new { plan.MonthlyPrice, plan.TrialDays });
        await _db.SaveChangesAsync();
        TempData["PriceMessage"] = "AI plan updated. Existing trial dates and paid subscriptions remain unchanged.";
        return RedirectToAction(nameof(Subscriptions), new { type = "AI" });
    }

    [HttpPost("admin-subscriptions/ai-access")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeAiAccess(int id, bool active, [FromServices] AuditLogService audit)
    {
        var subscription = await _db.AISubscriptions.FindAsync(id);
        if (subscription == null) return NotFound();
        var now = DateTime.UtcNow;
        if (subscription.PaidUntil > now)
        {
            TempData["PriceMessage"] = "Paid AI access cannot be changed with the complimentary trial control.";
            return RedirectToAction(nameof(Subscriptions), new { type = "AI" });
        }
        var before = new { subscription.TrialEndDate };
        subscription.TrialEndDate = active ? now.AddDays(30) : now;
        audit.Stage(User, active ? "AITrialGranted" : "AITrialEnded", "AISubscription", id,
            "Complimentary AI access changed; no payment recorded.", before, new { subscription.TrialEndDate });
        await _db.SaveChangesAsync();
        TempData["PriceMessage"] = active ? "30 days of complimentary AI access granted. No payment recorded." : "Complimentary AI access ended.";
        return RedirectToAction(nameof(Subscriptions), new { type = "AI" });
    }
    [HttpPost("admin-subscriptions/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, bool active, [FromServices] AuditLogService audit)
    {
        var subscription = await _db.ProviderSubscriptions.Include(s => s.Plan).FirstOrDefaultAsync(s => s.ProviderSubscriptionId == id);
        if (subscription == null) return NotFound();
        if (active && (!subscription.Plan.IsActive || (subscription.TrialEndDate < DateTime.UtcNow && !(subscription.PaidUntil >= DateTime.UtcNow))))
        {
            TempData["PriceMessage"] = "Extend the subscription before reactivating it.";
            return RedirectToAction(nameof(Subscriptions));
        }
        var before = new { subscription.IsActive };
        subscription.IsActive = active;
        audit.Stage(User, active ? "SubscriptionActivated" : "SubscriptionDeactivated", "ProviderSubscription", id, "Subscription status saved.", before, new { subscription.IsActive });
        await _db.SaveChangesAsync();
        TempData["PriceMessage"] = "Subscription status updated.";
        return RedirectToAction(nameof(Subscriptions));
    }

    [HttpPost("admin-subscriptions/extend")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Extend(int id, int days, [FromServices] AuditLogService audit)
    {
        if (!ModelState.IsValid || days < 1 || days > 365) return BadRequest();
        var subscription = await _db.ProviderSubscriptions.FindAsync(id);
        if (subscription == null) return NotFound();
        var end = subscription.TrialEndDate;
        if (subscription.PaidUntil.HasValue && subscription.PaidUntil.Value > end)
            end = subscription.PaidUntil.Value;
        if (end < DateTime.UtcNow) end = DateTime.UtcNow;
        var before = new { subscription.TrialEndDate };
        subscription.TrialEndDate = end.AddDays(days);
        audit.Stage(User, "SubscriptionExtended", "ProviderSubscription", id, "Complimentary access extended; no payment recorded.", before, new { subscription.TrialEndDate });
        await _db.SaveChangesAsync();
        TempData["PriceMessage"] = "Complimentary access extended. No payment recorded.";
        return RedirectToAction(nameof(Subscriptions));
    }
}
