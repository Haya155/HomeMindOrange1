using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers;

[Area("ServiceCenter")]
[Authorize(Roles = "ServiceCenter")]
public class SubscriptionController : Controller
{
    private readonly ApplicationDbContext _db;

    public SubscriptionController(ApplicationDbContext db) => _db = db;

    [HttpGet("service-center-subscription")]
    public async Task<IActionResult> Subscription()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Forbid();
        var center = await _db.ServiceCenters.FirstOrDefaultAsync(c => c.UserId == userId);
        if (center == null) return NotFound();
        ViewBag.CenterName = center.Name;
        ViewBag.Plan = await _db.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "ServiceCenter" && p.IsActive);
        var subscriptions = await _db.ProviderSubscriptions.Include(s => s.Plan)
            .Where(s => s.ServiceCenterId == center.ServiceCenterId && s.Plan.ProviderType == "ServiceCenter")
            .OrderByDescending(s => s.StartDate).ToListAsync();
        return LocalRedirect("/provider-plans");
    }
}
