using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers;

[Area("ServiceCenter")]
[Authorize(Roles = "ServiceCenter")]
public class HistoryController : Controller
{
    private readonly ApplicationDbContext _context;

    public HistoryController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("service-center-history")]
    public async Task<IActionResult> History()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Challenge();

        var center = await _context.ServiceCenters.AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId);
        if (center == null) return NotFound();

        ViewBag.CenterName = center.Name;
        var requests = await _context.ServiceRequests.AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.Device).ThenInclude(d => d.Manufacturer)
            .Include(r => r.Technician).ThenInclude(t => t!.User)
            .Include(r => r.StatusHistory)
            .Where(r => r.ServiceCenterId == center.ServiceCenterId && r.RequestStatus == "Completed")
            .OrderByDescending(r => r.CompletedAt)
            .ToListAsync();

        return View(requests);
    }
}
