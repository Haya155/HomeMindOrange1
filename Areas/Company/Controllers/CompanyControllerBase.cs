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
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) { context.Result = Challenge(); return; }
        var company = await db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == userId);
        if (company == null) { context.Result = new ForbidResult(); return; }
        if (company.RequiresVerification && !company.IsApproved)
        {
            if (context.Controller is DashboardController && context.ActionDescriptor.RouteValues["action"] == "Dashboard" ||
                context.Controller is ProfileController && context.ActionDescriptor.RouteValues["action"] == "Profile")
            { await next(); return; }
            context.Result = Redirect("/company-dashboard");
            return;
        }
        if (context.Controller is SubscriptionController) { await next(); return; }
        var now = DateTime.UtcNow;
        var active = await db.ProviderSubscriptions.AnyAsync(s => s.Company != null &&
            s.Company.UserId == userId && s.IsActive && s.Plan.IsActive && s.Plan.ProviderType == "Company" && s.StartDate <= now &&
            (s.TrialEndDate >= now || s.PaidUntil >= now));
        if (!active) { context.Result = Redirect("/company-subscription"); return; }
        await next();
    }
}
