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
        if (company.RequiresVerification && (!company.IsApproved || company.IsRejected))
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
        var settling = context.Controller is InvoicePaymentController or EstimateApprovalController or RequestsController or MaintenanceController or NotificationsController ||
            (context.Controller is LiveDispatchController && context.ActionDescriptor.RouteValues["action"] == "Cancel");
        var enabled = active || await db.ProviderSubscriptions.AnyAsync(s => s.CompanyId == company.CompanyId && s.IsActive && s.Plan.IsActive && s.StartDate <= now);
        if (!active && !(settling && enabled)) { context.Result = Redirect("/company-subscription"); return; }
        // A branch filter is a navigation context, never an authorization grant.
        if (context.ModelState.TryGetValue("locationId", out var branchState) && branchState.Errors.Count > 0)
        { context.Result = BadRequest("Invalid branch."); return; }
        if (context.ActionArguments.TryGetValue("locationId", out var value) && value is int locationId)
        {
            if (!await db.CompanyLocations.AnyAsync(l => l.CompanyLocationId == locationId && l.CompanyId == company.CompanyId))
            { context.Result = NotFound(); return; }
            ViewData["WorkspaceBranchId"] = locationId;
        }
        await next();
    }
}
