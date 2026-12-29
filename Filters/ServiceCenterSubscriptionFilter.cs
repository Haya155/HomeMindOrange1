using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Filters;

public class ServiceCenterSubscriptionFilter : IAsyncActionFilter
{
    private readonly ApplicationDbContext _db;

    public ServiceCenterSubscriptionFilter(ApplicationDbContext db) => _db = db;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.RouteData.Values.TryGetValue("area", out var area) ||
            !string.Equals(area?.ToString(), "ServiceCenter", StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }

        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true || !user.IsInRole("ServiceCenter"))
        {
            context.Result = new ForbidResult();
            return;
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var center = await _db.ServiceCenters.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == userId);
        if (center == null || (center.IsRejected && !center.RequiresVerification)) { context.Result = new ForbidResult(); return; }
        if (center.RequiresVerification && (!center.IsApproved || center.IsRejected))
        {
            if (context.Controller is Areas.ServiceCenter.Controllers.DashboardController && context.ActionDescriptor.RouteValues["action"] == "Dashboard" ||
                context.Controller is Areas.ServiceCenter.Controllers.ProfileController && context.ActionDescriptor.RouteValues["action"] == "Profile")
            { await next(); return; }
            context.Result = new RedirectResult("/service-center-dashboard"); return;
        }
        if (!center.IsApproved)
        {
            if (context.Controller is Areas.ServiceCenter.Controllers.ProfileController or Areas.ServiceCenter.Controllers.SubscriptionController || context.ActionDescriptor.RouteValues.TryGetValue("action", out var action) && action == "PendingApproval") { await next(); return; }
            context.Result = new RedirectResult("/service-center-pending"); return;
        }
        if (context.Controller is Areas.ServiceCenter.Controllers.SubscriptionController) { await next(); return; }
        var now = DateTime.UtcNow;
        var active = userId != null && await _db.ProviderSubscriptions.AnyAsync(s =>
            s.ServiceCenter != null && s.ServiceCenter.UserId == userId &&
            s.IsActive && s.Plan.IsActive && s.Plan.ProviderType == "ServiceCenter" &&
            s.StartDate <= now && (s.TrialEndDate >= now || s.PaidUntil >= now));

        var settling = context.Controller is Areas.ServiceCenter.Controllers.CompletionController or Areas.ServiceCenter.Controllers.HistoryController or Areas.ServiceCenter.Controllers.NotificationsController ||
            (context.Controller is Areas.ServiceCenter.Controllers.RequestsController && context.ActionDescriptor.RouteValues["action"] is "Requests" or "Reject");
        var enabled = active || await _db.ProviderSubscriptions.AnyAsync(s => s.ServiceCenterId == center.ServiceCenterId && s.IsActive && s.Plan.IsActive && s.StartDate <= now);
        if (!active && !(settling && enabled))
        {
            context.Result = new RedirectToActionResult("Subscription", "Subscription", new { area = "ServiceCenter" });
            return;
        }

        await next();
    }
}
