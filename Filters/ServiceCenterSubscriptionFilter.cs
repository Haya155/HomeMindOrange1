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
            !string.Equals(area?.ToString(), "ServiceCenter", StringComparison.OrdinalIgnoreCase) ||
            context.Controller is Areas.ServiceCenter.Controllers.SubscriptionController)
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
        var now = DateTime.UtcNow;
        var active = userId != null && await _db.ProviderSubscriptions.AnyAsync(s =>
            s.ServiceCenter != null && s.ServiceCenter.UserId == userId &&
            s.IsActive && s.Plan.IsActive && s.Plan.ProviderType == "ServiceCenter" &&
            s.StartDate <= now && (s.TrialEndDate >= now || s.PaidUntil >= now));

        if (!active)
        {
            context.Result = new RedirectToActionResult("Subscription", "Subscription", new { area = "ServiceCenter" });
            return;
        }

        await next();
    }
}
