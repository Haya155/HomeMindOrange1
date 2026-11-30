
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HomeMindOrange1.ViewModels;
using Microsoft.EntityFrameworkCore;


namespace HomeMindOrange1.Areas.Individual.Controllers
{
    [Area("Individual")]
    [Authorize(Roles = "Individual")]
    public class ServicesHistoryController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ServicesHistoryController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet("services-history")]
        public async Task<IActionResult> ServicesHistory()
        {
            var userId = _userManager.GetUserId(User);
            var requests = await _context.ServiceRequests
                .AsNoTracking()
                .Include(r => r.Device).ThenInclude(d => d.Manufacturer)
                .Include(r => r.Technician).ThenInclude(t => t!.User)
                .Include(r => r.ServiceCenter)
                .Include(r => r.ProblemReport)
                .Include(r => r.Invoice)
                .Include(r => r.Payment)
                .Include(r => r.Review)
                .Include(r => r.WarrantyClaim)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View("~/Areas/Individual/Views/ServicesHistory/ServicesHistory.cshtml", requests);
        }
    }
}
