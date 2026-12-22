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
    public class AgentsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AgentsController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet("admin-agents")]
        public async Task<IActionResult> Agents(string? search)
        {
            var centers = await _db.ServiceCenters.Include(c => c.User)
                .Include(c => c.Brands).ThenInclude(b => b.Manufacturer)
                .Include(c => c.Technicians).AsNoTracking().ToListAsync();
            ViewBag.TotalCenters = centers.Count;
            ViewBag.TotalStaff = centers.Sum(c => c.Technicians.Count);
            var plan = await _db.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "ServiceCenter" && p.IsActive);
            ViewBag.PlanPrice = plan == null ? "—" : plan.MonthlyPrice + " " + plan.Currency;
            ViewBag.Search = search;
            if (!string.IsNullOrWhiteSpace(search))
            {
                centers = centers.Where(c => c.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || (c.User.Email ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            var rows = new List<AdminAgentViewModel>();
            foreach (var center in centers)
            {
                var now = DateTime.UtcNow;
                var subscription = await _db.ProviderSubscriptions.Include(s => s.Plan)
                    .Where(s => s.ServiceCenterId == center.ServiceCenterId)
                    .OrderByDescending(s => s.IsActive && (s.TrialEndDate >= now || s.PaidUntil >= now))
                    .ThenByDescending(s => s.StartDate).FirstOrDefaultAsync();
                var row = new AdminAgentViewModel();
                row.Center = center;
                row.Subscription = subscription;
                row.SubscriptionStatus = GetSubscriptionStatus(subscription);
                rows.Add(row);
            }
            return View(rows);
        }

        [HttpPost("admin-agents/approval")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeApproval(int id, bool approve)
        {
            var center = await _db.ServiceCenters.FindAsync(id);
            if (center == null) return NotFound();
            if (center.RequiresVerification) return RedirectToAction("Review", "BusinessVerification", new { area = "Admin", kind = "agent", id });
            center.IsApproved = approve;
            center.IsRejected = !approve;
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Agents));
        }

        private string GetSubscriptionStatus(ProviderSubscription? subscription)
        {
            if (subscription == null) return "No subscription";
            if (!subscription.IsActive || !subscription.Plan.IsActive) return "Inactive";
            if (subscription.PaidUntil >= DateTime.UtcNow) return "Active";
            if (subscription.TrialEndDate >= DateTime.UtcNow) return "Free trial";
            return "Expired";
        }
    }
}
