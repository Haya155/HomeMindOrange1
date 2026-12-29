using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace HomeMindOrange1.Filters;
public class BusinessVerificationFilter(ApplicationDbContext db) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        var controller = context.ActionDescriptor.RouteValues.TryGetValue("controller", out var name) ? name : null;
        if (user.Identity?.IsAuthenticated == true && controller != "BusinessApplication" && controller != "Account" && controller != "Preferences" && !(controller == "Home" && context.ActionDescriptor.RouteValues["action"] == "Error"))
        {
            var area = context.ActionDescriptor.RouteValues.TryGetValue("area", out var areaName) ? areaName : null;
            var action = context.ActionDescriptor.RouteValues.TryGetValue("action", out var actionName) ? actionName : null;
            var basicPage = (area == "ServiceCenter" && user.IsInRole("ServiceCenter") ||
                             area == "Company" && user.IsInRole("CompanyAdmin")) &&
                            ((controller == "Dashboard" && action == "Dashboard") ||
                             (controller == "Profile" && action == "Profile"));
            if (basicPage) { await next(); return; }
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if ((user.IsInRole("CompanyAdmin") && await db.Companies.AnyAsync(c => c.UserId == id && c.RequiresVerification && !c.IsApproved)) ||
                (user.IsInRole("ServiceCenter") && await db.ServiceCenters.AnyAsync(c => c.UserId == id && c.RequiresVerification && !c.IsApproved)))
            { context.Result = new RedirectResult(user.IsInRole("CompanyAdmin") ? "/company-dashboard" : "/service-center-dashboard"); return; }
        }
        await next();
    }
}
