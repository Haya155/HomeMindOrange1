using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers;

[Area("Company")]
[Authorize(Roles = "CompanyAdmin")]
public class MaintenanceController : CompanyControllerBase
{
    private readonly ApplicationDbContext _db;
    public MaintenanceController(ApplicationDbContext db) : base(db) { _db = db; }

    [HttpGet("company-maintenance")]
    public async Task<IActionResult> Maintenance()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = await _db.Companies.Where(c => c.UserId == userId).Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
        if (companyId == null) return Forbid();
        var items = await _db.ServiceRequests.AsNoTracking()
            .Where(r => r.Device.CompanyId == companyId && r.RequestStatus == "Completed")
            .Include(r => r.Device).ThenInclude(d => d.CompanyLocation)
            .Include(r => r.Device).ThenInclude(d => d.Category)
            .Include(r => r.Technician).ThenInclude(t => t!.User)
            .Include(r => r.ServiceCenter).Include(r => r.Payment).Include(r => r.Invoice)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();
        return View(items);
    }
}
