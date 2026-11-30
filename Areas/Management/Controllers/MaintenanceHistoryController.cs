using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Management.Controllers
{
    [Area("Management")]
    [Authorize(Roles = "Individual,CompanyAdmin,Admin")]
    public class MaintenanceHistoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MaintenanceHistoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("management/maintenance-history")]
        public async Task<IActionResult> MaintenanceHistory()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var requests = _context.ServiceRequests
                .Include(r => r.Device)
                    .ThenInclude(d => d.Manufacturer)
                .Include(r => r.Technician)
                    .ThenInclude(t => t!.User)
                .Include(r => r.ServiceCenter)
                .Include(r => r.Invoice)
                .Include(r => r.Payment)
                .Where(r => r.RequestStatus == "Completed");

            if (User.IsInRole("Individual"))
            {
                requests = requests.Where(r =>
                    r.Device.UserId == userId &&
                    r.Device.CompanyId == null);
            }
            else if (User.IsInRole("CompanyAdmin"))
            {
                requests = requests.Where(r =>
                    r.Device.Company != null &&
                    r.Device.Company.UserId == userId);
            }

            var history = await requests
                .OrderByDescending(r => r.CompletedAt)
                .ToListAsync();

            return View(history);
        }
    }
}