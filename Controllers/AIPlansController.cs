using HomeMindOrange1.Data;
using HomeMindOrange1.Services;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Controllers;

[Authorize(Roles = "Individual,CompanyAdmin,Technician,ServiceCenter")]
[Route("ai-plans")]
public class AIPlansController(ApplicationDbContext db, AISubscriptionService subscriptions,
    UserManager<ApplicationUser> users) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var userId = users.GetUserId(User);
        if (userId == null) return Challenge();
        var status = await subscriptions.GetStatusAsync(userId);
        var free = await db.AIPlans.AsNoTracking().SingleAsync(p => !p.IsPremium);
        var premium = await db.AIPlans.AsNoTracking().SingleAsync(p => p.IsPremium);
        DeviceInsightsSummary? insights = null;
        if (User.IsInRole("Individual") || User.IsInRole("CompanyAdmin"))
        {
            var individual = User.IsInRole("Individual");
            var devices = db.Devices.AsNoTracking().Include(d => d.Manufacturer)
                .Include(d => d.ServiceRequests).ThenInclude(r => r.Invoice).AsSplitQuery();
            devices = individual
                ? devices.Where(d => d.UserId == userId && d.CompanyId == null)
                : devices.Where(d => d.Company != null && d.Company.UserId == userId);
            insights = DeviceInsights.Summarize(await devices.ToListAsync(), DateTime.UtcNow, individual);
        }
        return View(new HomeMindOrange1.ViewModels.AIPlansViewModel(free, premium, status, insights));
    }
}
