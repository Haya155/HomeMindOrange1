using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class SubscriptionsController : Controller
{
    private readonly ApplicationDbContext _db;
    public SubscriptionsController(ApplicationDbContext db) { _db = db; }
    [HttpGet("admin-subscriptions")]
    public async Task<IActionResult> Subscriptions()
    {
        ViewBag.Plans = await _db.ProviderPlans.Where(p => p.ProviderType == "Technician" || p.ProviderType == "ServiceCenter").ToListAsync();
        return View(await _db.ProviderSubscriptions.Include(s => s.Plan).Include(s => s.Technician).ThenInclude(t => t!.User).ToListAsync());
    }
    [HttpPost("admin-subscriptions/price")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePrice(int id, decimal price)
    {
        if (!ModelState.IsValid || price <= 0 || price > 100000 || decimal.Round(price, 2) != price) return BadRequest("Invalid price.");
        var plan = await _db.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderPlanId == id && (p.ProviderType == "Technician" || p.ProviderType == "ServiceCenter"));
        if (plan == null) return NotFound();
        plan.MonthlyPrice = price;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Subscriptions));
    }
}
