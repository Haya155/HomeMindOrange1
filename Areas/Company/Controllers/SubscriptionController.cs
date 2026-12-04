using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers;

[Area("Company")]
[Authorize(Roles = "CompanyAdmin")]
public class SubscriptionController : CompanyControllerBase
{
    private readonly ApplicationDbContext _db;
    public SubscriptionController(ApplicationDbContext db) : base(db) => _db = db;

    [HttpGet("company-subscription")]
    public async Task<IActionResult> Subscription()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Challenge();
        var company = await _db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == userId);
        if (company == null) return NotFound();
        ViewBag.CompanyName = company.Name;
        ViewBag.Plan = await _db.ProviderPlans.AsNoTracking().FirstOrDefaultAsync(p => p.ProviderType == "Company" && p.IsActive);
        var subscriptions = await _db.ProviderSubscriptions.AsNoTracking().Include(s => s.Plan).Include(s => s.Payments)
            .Where(s => s.CompanyId == company.CompanyId && s.Plan.ProviderType == "Company")
            .OrderByDescending(s => s.StartDate).ToListAsync();
        return View(subscriptions);
    }
}
