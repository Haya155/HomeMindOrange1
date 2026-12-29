using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HomeMindOrange1.ViewModels;

namespace HomeMindOrange1.Areas.Individual.Controllers
{
    [Area("Individual")]
    [Authorize(Roles = "Individual")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var today = HomeMindOrange1.Services.JordanTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1).AddHours(-3);
            var devices = _context.Devices.AsNoTracking().Where(d => d.UserId == user.Id && d.CompanyId == null);
            var requests = _context.ServiceRequests.AsNoTracking().Where(r => r.UserId == user.Id);
            var expiring = devices.Where(d => d.WarrantyEndDate >= today && d.WarrantyEndDate < today.AddDays(31));

            var model = new IndividualDashboardViewModel
            {
                FullName = user.FullName,
                DeviceCount = await devices.CountAsync(),
                RequestCount = await requests.CountAsync(r => r.CreatedAt >= monthStart && r.CreatedAt < monthStart.AddMonths(1)),
                ActiveCount = await requests.CountAsync(r => r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" || (r.RequestStatus == "WaitingApproval" || r.RequestStatus == "AwaitingPayment")),
                WarrantyCount = await expiring.CountAsync(),
                RecentServices = await requests.Include(r => r.Device).ThenInclude(d => d.Manufacturer).Include(r => r.Estimates).Include(r => r.Payment).Include(r => r.Invoice).OrderByDescending(r => r.RequestStatus == "WaitingApproval" || r.RequestStatus == "AwaitingPayment").ThenByDescending(r => r.CreatedAt).Take(3).ToListAsync(),
                ExpiringDevice = await expiring.Include(d => d.Manufacturer).OrderBy(d => d.WarrantyEndDate).FirstOrDefaultAsync(),
                Devices = await devices.Include(d => d.Manufacturer).OrderByDescending(d => d.DeviceId).Take(3).ToListAsync()
            };
            return View("~/Areas/Individual/Views/Dashboard/Dashboard.cshtml", model);
        }
    }
}
