using HomeMindOrange1.Data;
using HomeMindOrange1.Areas.Individual.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Management.Controllers
{
    [Area("Management")]
    [Authorize(Roles = "Individual,CompanyAdmin")]
    public class MaintenanceHistoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MaintenanceHistoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("management/maintenance-history")]
        public async Task<IActionResult> MaintenanceHistory(int pageNumber = 1, int? deviceId = null, int? recordId = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId)) return Challenge();
            // Individuals now use one history; keep legacy device/record links working.
            if (User.IsInRole("Individual"))
                return RedirectToAction("ServicesHistory", "ServicesHistory", new { area = "Individual", deviceId, details = recordId, completedPage = recordId.HasValue ? (int?)null : pageNumber, filter = recordId.HasValue ? "all" : "completed" });
            var requests = _context.ServiceRequests.AsNoTracking()
                .Include(r => r.Device)
                    .ThenInclude(d => d.Manufacturer)
                .Include(r => r.Technician)
                    .ThenInclude(t => t!.User)
                .Include(r => r.ServiceCenter)
                .Include(r => r.Invoice).ThenInclude(i => i!.Items)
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

            if (deviceId.HasValue) requests = requests.Where(r => r.DeviceId == deviceId.Value);
            ViewBag.Total = await requests.CountAsync();
            ViewBag.Invoiced = await requests.SumAsync(r => r.Invoice == null ? 0m : r.Invoice.TotalAmount);
            ViewBag.Items = await requests.Where(r => r.Invoice != null).SelectMany(r => r.Invoice!.Items).CountAsync();
            ViewBag.Devices = await requests.Select(r => r.DeviceId).Distinct().CountAsync();
            var paged = await IndividualPaging.Apply(requests.OrderByDescending(r => r.CompletedAt).ThenByDescending(r => r.ServiceRequestId), ViewData, pageNumber);
            var history = await paged.ToListAsync();
            var first = history.FirstOrDefault(r => r.ServiceRequestId == recordId) ?? history.FirstOrDefault();
            ViewBag.SelectedRecord = first?.ServiceRequestId;
            ViewBag.DeviceServices = first == null ? 0 : await requests.CountAsync(r => r.DeviceId == first.DeviceId);

            return View(history);
        }
    }
}