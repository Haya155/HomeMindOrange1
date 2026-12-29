using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Technician.Controllers
{
    [Area("Technician")]
    [Authorize(Roles = "Technician")]
    public class DashboardController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(
            ApplicationDbContext context,
            SignInManager<ApplicationUser> signInManager)
            : base(context, signInManager)
        {
            _context = context;
        }

        [HttpGet("/technician-pending-approval")]
        public IActionResult PendingApproval() => View("PendingApproval");

        [HttpGet("/technician-dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.UserId == userId);

            if (technician == null || technician.User == null)
            {
                return NotFound();
            }

            var requests = await _context.ServiceRequests
                .Include(r => r.User)
                .Include(r => r.Device)
                .Where(r => r.TechnicianId == technician.TechnicianId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            ViewBag.IsApproved = technician.IsApproved;
            ViewBag.FullName = technician.User.FullName;

            ViewBag.NewRequests = requests.Count(r =>
                r.RequestStatus == "Pending");

            ViewBag.ActiveServices = requests.Count(r =>
                r.RequestStatus == "Assigned" ||
                r.RequestStatus == "InProgress" ||
                (r.RequestStatus == "WaitingApproval" || r.RequestStatus == "AwaitingPayment"));

            ViewBag.CompletedServices = requests.Count(r =>
                r.RequestStatus == "Completed");

            ViewBag.RecentRequests = requests
                .Where(r => r.RequestStatus == "Pending")
                .Take(3)
                .ToList();

            return View();
        }
    }
}