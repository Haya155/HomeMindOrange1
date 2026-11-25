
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
    public class MyTechniciansController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public MyTechniciansController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet("my-technicians")]
        public async Task<IActionResult> MyTechnicians()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var completedRequests = await _context.ServiceRequests
                .AsNoTracking()
                .Where(r => r.UserId == userId && r.RequestStatus == "Completed" && r.TechnicianId != null)
                .Include(r => r.Technician).ThenInclude(t => t!.User)
                .Include(r => r.Review)
                .OrderByDescending(r => r.CompletedAt ?? r.CreatedAt)
                .ToListAsync();

            return View(completedRequests);
        }
    }
}
