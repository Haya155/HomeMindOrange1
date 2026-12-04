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
        return View(new HomeMindOrange1.ViewModels.AIPlansViewModel(free, premium, status));
    }
}
