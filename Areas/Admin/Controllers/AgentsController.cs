using HomeMindOrange1.Areas.Admin.Infrastructure;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.ViewModels;

namespace HomeMindOrange1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AgentsController(ApplicationDbContext db) : Controller
    {
        private readonly ApplicationDbContext _db = db;

        [HttpGet("admin-agents")]
        public async Task<IActionResult> Agents(string? search, int pageNumber = 1)
        {
            var all = _db.ServiceCenters.AsNoTracking();
            ViewBag.TotalCenters = await all.CountAsync();
            ViewBag.TotalStaff = await _db.Technicians.CountAsync(t => t.ServiceCenterId != null);
            var plan = await _db.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "ServiceCenter" && p.IsActive);
            ViewBag.PlanPrice = plan == null ? "—" : plan.MonthlyPrice + " " + plan.Currency;
            ViewBag.Search = search;
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToUpper();
                all = all.Where(c => c.Name.ToUpper().Contains(term) || (c.User.Email ?? "").ToUpper().Contains(term));
            }
            var paged = await this.PageAsync(all.OrderBy(c => c.ServiceCenterId), pageNumber);
            var centers = await paged.Include(c => c.User).Include(c => c.Brands).ThenInclude(b => b.Manufacturer).Include(c => c.Technicians).ToListAsync();
            var rows = new List<AdminAgentViewModel>();
            foreach (var center in centers)
            {
                var now = DateTime.UtcNow;
                var subscription = await _db.ProviderSubscriptions.Include(s => s.Plan)
                    .Where(s => s.ServiceCenterId == center.ServiceCenterId)
                    .OrderByDescending(s => s.IsActive && (s.TrialEndDate >= now || s.PaidUntil >= now))
                    .ThenByDescending(s => s.StartDate).FirstOrDefaultAsync();
                var row = new AdminAgentViewModel
                {
                    Center = center,
                    Subscription = subscription,
                    SubscriptionStatus = GetSubscriptionStatus(subscription)
                };
                rows.Add(row);
            }
            return View(rows);
        }

        [HttpPost("admin-agents/approval")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeApproval(int id, bool approve, [FromServices] AuditLogService audit)
        {
            var center = await _db.ServiceCenters.FindAsync(id);
            if (center == null) return NotFound();
            if (center.RequiresVerification) return RedirectToAction("Review", "BusinessVerification", new { area = "Admin", kind = "agent", id });
            var before = new { center.IsApproved, center.IsRejected };
            center.IsApproved = approve;
            center.IsRejected = !approve;
            audit.Stage(User, approve ? "AgentApproved" : "AgentRejected", "ServiceCenter", id, "Service center decision saved.", before, new { center.IsApproved, center.IsRejected });
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Agents));
        }

        private static string GetSubscriptionStatus(ProviderSubscription? subscription)
        {
            if (subscription == null) return "No subscription";
            if (!subscription.IsActive || !subscription.Plan.IsActive) return "Inactive";
            if (subscription.PaidUntil >= DateTime.UtcNow) return "Active";
            if (subscription.TrialEndDate >= DateTime.UtcNow) return "Free trial";
            return "Expired";
        }
    }
}
