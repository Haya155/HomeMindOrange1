using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class DashboardController : CompanyControllerBase
    {
        private readonly ApplicationDbContext _context;
        public DashboardController(ApplicationDbContext context) : base(context) { _context = context; }

        [HttpGet("company-dashboard")]
        public async Task<IActionResult> Dashboard(int? locationId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Challenge();
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserId == userId);
            if (company == null) return NotFound();
            ViewBag.VerificationPending = company.RequiresVerification && (!company.IsApproved || company.IsRejected);
            ViewBag.VerificationRejected = company.IsRejected;
            if (ViewBag.VerificationPending == true)
            {
                ViewBag.CompanyName = company.Name;
                return View();
            }
            var id = company.CompanyId;
            var devices = _context.Devices.Where(d => d.CompanyId == id && (!locationId.HasValue || d.CompanyLocationId == locationId));
            var requests = _context.ServiceRequests.Where(r => r.Device.CompanyId == id && (!locationId.HasValue || r.Device.CompanyLocationId == locationId));
            var now = DateTime.UtcNow;
            var today = now.AddHours(3).Date;
            var monthStart = new DateTime(today.Year, today.Month, 1).AddHours(-3);
            var monthEnd = monthStart.AddHours(3).AddMonths(1).AddHours(-3);
            ViewBag.CompanyName = company.Name;
            ViewBag.Locations = await _context.CompanyLocations.CountAsync(l => l.CompanyId == id && (!locationId.HasValue || l.CompanyLocationId == locationId));
            ViewBag.Devices = await devices.CountAsync();
            ViewBag.UnderWarranty = await devices.CountAsync(d => d.WarrantyEndDate >= today);
            ViewBag.Expired = await devices.CountAsync(d => d.WarrantyEndDate < today);
            ViewBag.Unknown = await devices.CountAsync(d => d.WarrantyEndDate == null);
            ViewBag.Open = await requests.CountAsync(r => r.RequestStatus == "Pending" || r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" || (r.RequestStatus == "WaitingApproval" || r.RequestStatus == "AwaitingPayment") || r.RequestStatus == "Escalated");
            ViewBag.Completed = await requests.CountAsync(r => r.RequestStatus == "Completed");
            ViewBag.PendingApproval = await requests.CountAsync(r => r.RequestStatus == "WaitingApproval");
            ViewBag.PendingPayment = await requests.CountAsync(r => r.Invoice != null && r.RequestStatus == "AwaitingPayment");
            ViewBag.Cost = await _context.Payments.Where(p => p.ServiceRequest.Device.CompanyId == id && (!locationId.HasValue || p.ServiceRequest.Device.CompanyLocationId == locationId) && p.PaymentStatus == "Paid" && p.PaidAt >= monthStart && p.PaidAt < monthEnd).SumAsync(p => (decimal?)p.Amount) ?? 0m;
            ViewBag.BranchOptions = await _context.CompanyLocations.AsNoTracking().Where(l => l.CompanyId == id).OrderBy(l => l.Name).ToListAsync();
            ViewBag.SelectedBranch = locationId;
            ViewBag.Insights = await CompanyInsights.Load(_context, id, locationId);
            ViewBag.Plan = await _context.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "Company" && p.IsActive);
            ViewBag.Subscription = await _context.ProviderSubscriptions.Where(s => s.CompanyId == id)
                .OrderByDescending(s => s.IsActive && (s.TrialEndDate > now || s.PaidUntil > now))
                .ThenByDescending(s => s.StartDate).FirstOrDefaultAsync();
            return View();
        }
    }
}
