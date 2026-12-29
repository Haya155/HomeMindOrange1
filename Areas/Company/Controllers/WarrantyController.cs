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
    public async Task<IActionResult> Warranty(int? locationId, string? attention, string? tab, int pageNumber = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = await _db.Companies.Where(c => c.UserId == userId).Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
        if (companyId == null) return Forbid();
        var insights = await CompanyInsights.Load(_db, companyId.Value, locationId);
        var today = insights.Today;
        var ids = insights.Assets.Where(a => attention switch
        {
            "overdue" => a.Due.HasValue && a.Due.Value.Date < today,
            "upcoming" => a.Due.HasValue && a.Due.Value.Date >= today && a.Due.Value.Date <= today.AddDays(30),
            "reminder" => a.Due.HasValue && a.Due.Value.Date >= today && a.Due.Value.Date <= today.AddDays(a.ReminderDays),
            "warranty" => a.Warranty.HasValue && a.Warranty.Value.Date >= today && a.Warranty.Value.Date <= today.AddDays(30),
            _ => true
        }).Select(a => a.Id).ToHashSet();
        var schedule = tab == "schedule" || (tab == null && attention is "overdue" or "upcoming" or "reminder");
        var filtered = insights.Assets.Where(a => ids.Contains(a.Id)).ToList();
        ViewBag.Active = filtered.Count(a => a.Warranty.HasValue && a.Warranty.Value.Date > today.AddDays(30));
        ViewBag.Soon = filtered.Count(a => a.Warranty.HasValue && a.Warranty.Value.Date >= today && a.Warranty.Value.Date <= today.AddDays(30));
        ViewBag.Expired = filtered.Count(a => a.Warranty.HasValue && a.Warranty.Value.Date < today);
        ViewBag.Unknown = filtered.Count(a => !a.Warranty.HasValue);
        ViewBag.Schedule = schedule;
        if (schedule) ids = filtered.Where(a => a.Due.HasValue).Select(a => a.Id).ToHashSet();
        var query = _db.Devices.AsNoTracking().Where(d => d.CompanyId == companyId && ids.Contains(d.DeviceId));
        var paged = await CompanyPaging.Apply(query.OrderBy(d => d.WarrantyEndDate).ThenBy(d => d.DeviceId), ViewData, pageNumber);
        var items = await paged.Include(d => d.CompanyLocation).Include(d => d.Manufacturer).ToListAsync();
        ViewBag.DueDates = filtered.ToDictionary(a => a.Id, a => a.Due);
        ViewBag.Attention = attention;
        ViewBag.BranchOptions = await _db.CompanyLocations.AsNoTracking().Where(l => l.CompanyId == companyId).OrderBy(l => l.Name).ToListAsync();
        ViewBag.SelectedBranch = locationId;
        return View(items);
    }
}
