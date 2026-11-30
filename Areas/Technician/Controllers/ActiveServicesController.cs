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
    public class ActiveServicesController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ActiveServicesController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager)
            : base(context, signInManager)
        {
            _context = context;
        }

        [HttpGet("technician-active-services")]
        public async Task<IActionResult> ActiveServices()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var requests = await _context.ServiceRequests
                .Include(r => r.User)
                .Include(r => r.Device)
                .Where(r => r.Technician != null && r.Technician.UserId == userId &&
                    r.Technician.IsApproved && !r.Technician.IsRejected &&
                    (r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" ||
                     r.RequestStatus == "WaitingApproval"))
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            return View(requests);
        }
    }
}
