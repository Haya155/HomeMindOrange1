using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers
{
    [Area("ServiceCenter")]
    [Authorize(Roles = "ServiceCenter")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("service-center-pending")]
        public IActionResult PendingApproval() => View();

        [HttpGet("service-center-dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var center = await _context.ServiceCenters
                .Include(c => c.Brands).ThenInclude(b => b.Manufacturer)
                .FirstOrDefaultAsync(c => c.UserId == userId);
            if (center == null) return NotFound();

            ViewBag.VerificationPending = center.RequiresVerification && (!center.IsApproved || center.IsRejected);
            ViewBag.VerificationRejected = center.IsRejected;
            if (ViewBag.VerificationPending == true)
            {
                ViewBag.CenterName = center.Name;
                ViewBag.Address = center.Address;
                ViewBag.Brands = string.Join(", ", center.Brands.Select(b => b.Manufacturer.Name));
                return View(new List<HomeMindOrange1.Models.ServiceRequest>());
            }
            var requests = _context.ServiceRequests.Where(r => r.ServiceCenterId == center.ServiceCenterId);
            var staff = _context.Technicians.Where(t => t.ServiceCenterId == center.ServiceCenterId);
            var now = DateTime.UtcNow;
            var local = now.AddHours(3);
            var monthStart = new DateTime(local.Year, local.Month, 1).AddHours(-3);
            var monthEnd = new DateTime(local.Year, local.Month, 1).AddMonths(1).AddHours(-3);
            ViewBag.CenterName = center.Name;
            ViewBag.Address = center.Address;
            ViewBag.Brands = string.Join(", ", center.Brands.Select(b => b.Manufacturer.Name));
            ViewBag.Pending = await requests.CountAsync(r => r.RequestStatus == "Pending");
            ViewBag.Active = await requests.CountAsync(r => r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" || r.RequestStatus == "WaitingApproval");
            ViewBag.Completed = await requests.CountAsync(r => r.RequestStatus == "Completed" && r.CompletedAt >= monthStart && r.CompletedAt < monthEnd);
            ViewBag.Staff = await staff.CountAsync();
            ViewBag.ShopOrders = await _context.ShopOrders.CountAsync(o => o.ServiceCenterId == center.ServiceCenterId && o.Status != "PendingPayment" && o.CreatedAt >= monthStart && o.CreatedAt < monthEnd);
            ViewBag.ShopSales = await _context.ShopOrders.Where(o => o.ServiceCenterId == center.ServiceCenterId && o.PaymentStatus == "Paid" && o.CreatedAt >= monthStart && o.CreatedAt < monthEnd).SumAsync(o => (decimal?)o.TotalJod) ?? 0m;
            ViewBag.Available = await staff.CountAsync(t => t.IsAvailable && t.IsApproved && !t.IsRejected);
            ViewBag.Plan = await _context.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "ServiceCenter" && p.IsActive);
            ViewBag.Subscription = await _context.ProviderSubscriptions
                .Where(s => s.ServiceCenterId == center.ServiceCenterId)
                .OrderByDescending(s => s.IsActive && (s.TrialEndDate >= now || s.PaidUntil >= now))
                .ThenByDescending(s => s.StartDate).FirstOrDefaultAsync();
            var latest = await requests.Include(r => r.Device).Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt).Take(5).ToListAsync();
            return View(latest);
        }
    }
}
