using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Technician.Controllers;

[Area("Technician")]
public class SubscriptionController : TechnicianControllerBase
{
    private readonly ApplicationDbContext _db;
    public SubscriptionController(ApplicationDbContext db, SignInManager<ApplicationUser> signInManager) : base(db, signInManager) { _db = db; }

    [HttpGet("technician-subscription")]
    public async Task<IActionResult> Subscription()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var subscriptions = await _db.ProviderSubscriptions.Include(s => s.Plan)
            .Where(s => s.Technician != null && s.Technician.UserId == userId)
            .OrderByDescending(s => s.StartDate).ToListAsync();
        ViewBag.Plan = await _db.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "Technician" && p.IsActive);
        return LocalRedirect("/provider-plans");
    }
}
