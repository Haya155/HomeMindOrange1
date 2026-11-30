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
    public class HistoryController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;

        public HistoryController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager)
            : base(context, signInManager)
        {
            _context = context;
        }

        [HttpGet("technician-history")]
        public async Task<IActionResult> History()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var requests = await _context.ServiceRequests
                .Include(r => r.User)
                .Include(r => r.Device)
                .Include(r => r.Invoice)
                .Include(r => r.Payment)
                .Include(r => r.Review)
                .AsNoTracking()
                .Where(r => r.Technician != null && r.Technician.UserId == userId &&
                    r.Technician.IsApproved && !r.Technician.IsRejected &&
                    r.Technician.TechnicianType == "Independent" &&
                    r.RequestStatus == "Completed")
                .OrderByDescending(r => r.CompletedAt)
                .ToListAsync();
            return View(requests);
        }
    }
}
