using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers;

public abstract class CompanyControllerBase(ApplicationDbContext db) : Controller
{
    protected ApplicationDbContext Db => db;

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.Controller is SubscriptionController) { await next(); return; }
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) { context.Result = Challenge(); return; }
        var now = DateTime.UtcNow;
        var active = await db.ProviderSubscriptions.AnyAsync(s => s.Company != null &&
            s.Company.UserId == userId && s.IsActive && s.Plan.IsActive && s.Plan.ProviderType == "Company" && s.StartDate <= now &&
            (s.TrialEndDate >= now || s.PaidUntil >= now));
        if (!active) { context.Result = Redirect("/company-subscription"); return; }
        await next();
    }
}
