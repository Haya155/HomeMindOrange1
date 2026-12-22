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
        public async Task<IActionResult> Dashboard()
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
            var devices = _context.Devices.Where(d => d.CompanyId == id);
            var requests = _context.ServiceRequests.Where(r => r.Device.CompanyId == id);
            var now = DateTime.UtcNow;
            var today = now.AddHours(3).Date;
            var monthStart = new DateTime(today.Year, today.Month, 1).AddHours(-3);
            var monthEnd = monthStart.AddHours(3).AddMonths(1).AddHours(-3);
            ViewBag.CompanyName = company.Name;
            ViewBag.Locations = await _context.CompanyLocations.CountAsync(l => l.CompanyId == id);
            ViewBag.Devices = await devices.CountAsync();
            ViewBag.UnderWarranty = await devices.CountAsync(d => d.WarrantyEndDate >= today);
            ViewBag.Expired = await devices.CountAsync(d => d.WarrantyEndDate < today);
            ViewBag.Unknown = await devices.CountAsync(d => d.WarrantyEndDate == null);
            ViewBag.Open = await requests.CountAsync(r => r.RequestStatus == "Pending" || r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" || r.RequestStatus == "WaitingApproval");
            ViewBag.Completed = await requests.CountAsync(r => r.RequestStatus == "Completed");
            ViewBag.Staff = await _context.Technicians.CountAsync(t => t.CompanyId == id);
            ViewBag.Cost = await _context.Payments.Where(p => p.ServiceRequest.Device.CompanyId == id && p.PaidAt >= monthStart && p.PaidAt < monthEnd).SumAsync(p => (decimal?)p.Amount) ?? 0m;
            ViewBag.Plan = await _context.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "Company" && p.IsActive);
            ViewBag.Subscription = await _context.ProviderSubscriptions.Where(s => s.CompanyId == id)
                .OrderByDescending(s => s.IsActive && (s.TrialEndDate > now || s.PaidUntil > now))
                .ThenByDescending(s => s.StartDate).FirstOrDefaultAsync();
            return View();
        }
    }
}
