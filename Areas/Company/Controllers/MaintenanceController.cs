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
    public async Task<IActionResult> Maintenance(int? locationId, DateTime? from, DateTime? to, string? search, int pageNumber = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = await _db.Companies.Where(c => c.UserId == userId).Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
        if (companyId == null) return Forbid();
        if (!ModelState.IsValid || from?.Date == DateTime.MinValue.Date || to?.Date == DateTime.MaxValue.Date || (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date)) return BadRequest("Invalid date range.");
        return RedirectToAction("Requests", "Requests", new { locationId, status = "completed", from = from?.ToString("yyyy-MM-dd"), to = to?.ToString("yyyy-MM-dd"), search, pageNumber });
    }
}
