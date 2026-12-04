using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers;

[Area("Company")]
[Authorize(Roles = "CompanyAdmin")]
public class WarrantyController : CompanyControllerBase
{
    private readonly ApplicationDbContext _db;
    public WarrantyController(ApplicationDbContext db) : base(db) { _db = db; }

    [HttpGet("company-warranty")]
    public async Task<IActionResult> Warranty()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = await _db.Companies.Where(c => c.UserId == userId).Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
        if (companyId == null) return Forbid();
        var items = await _db.Devices.AsNoTracking().Where(d => d.CompanyId == companyId)
            .Include(d => d.CompanyLocation).Include(d => d.Manufacturer)
            .Include(d => d.ServiceRequests).OrderBy(d => d.WarrantyEndDate).ToListAsync();
        return View(items);
    }
}
