using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Management.Controllers
{
    [Area("Management")]
    [Authorize(Roles = "Individual,CompanyAdmin,Admin")]
    public class RepairReplaceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RepairReplaceController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("management/repair-replace")]
        public async Task<IActionResult> RepairReplace(int? device, decimal? repairCost, decimal? replacementCost, decimal? oldAnnual, decimal? newAnnual, int? lifespan)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var query = _context.Devices.AsNoTracking().AsQueryable();

            if (User.IsInRole("Individual"))
                query = query.Where(d => d.UserId == userId && d.CompanyId == null);
            else if (User.IsInRole("CompanyAdmin"))
                query = query.Where(d => d.Company != null && d.Company.UserId == userId);

            var devices = await query.OrderBy(d => d.Name).ToListAsync();
            var selected = device.HasValue ? devices.FirstOrDefault(d => d.DeviceId == device) : devices.FirstOrDefault();
            if (device.HasValue && selected == null)
                return NotFound();

            ViewBag.SelectedDevice = selected;
            if (selected != null)
            {
                var history = await _context.ServiceRequests.AsNoTracking()
                    .Include(r => r.Invoice)
                    .Where(r => r.DeviceId == selected.DeviceId && r.RequestStatus == "Completed")
                    .ToListAsync();
                ViewBag.ServiceCount = history.Count;
                ViewBag.RepairCount = history.Count(r => r.ServiceType == "Repair");
                ViewBag.PreviousCost = history.Sum(r => r.Invoice?.TotalAmount ?? 0m);
            }

            if (!ModelState.IsValid || repairCost < 0 || replacementCost <= 0 || repairCost > 1000000000m || replacementCost > 1000000000m)
                ViewBag.Error = "Enter valid costs: repair must be zero or more and replacement must be greater than zero.";
            else
            {
                ViewBag.RepairCost = repairCost;
                ViewBag.ReplacementCost = replacementCost;
                if (oldAnnual.HasValue && newAnnual.HasValue && lifespan.HasValue)
                {
                    if (oldAnnual < 0 || newAnnual < 0 || oldAnnual > 1000000000m || newAnnual > 1000000000m || lifespan < 1 || lifespan > 10)
                        ViewBag.Error = "Enter valid annual costs and a lifespan between 1 and 10 years.";
                    else
                    {
                        ViewBag.OldAnnual = oldAnnual;
                        ViewBag.NewAnnual = newAnnual;
                        ViewBag.Lifespan = lifespan;
                    }
                }
            }
            return View(devices);
        }
    }
}
