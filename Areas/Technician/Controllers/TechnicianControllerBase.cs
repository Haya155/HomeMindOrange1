using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Filters;
namespace HomeMindOrange1.Areas.Technician.Controllers
{
    [Authorize(Roles = "Technician")]
    public abstract class TechnicianControllerBase : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;

        private readonly ApplicationDbContext _context;

        protected TechnicianControllerBase(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager)
        {
            _context = context;
            _signInManager = signInManager;
        }

        protected async Task<bool> IsApprovedAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return await _context.Technicians
                .AnyAsync(t => t.UserId == userId && t.IsApproved && !t.IsRejected);
        }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var technician = await _context.Technicians.AsNoTracking().FirstOrDefaultAsync(t => t.UserId == userId);
            if (technician == null || technician.IsRejected)
            {
                await _signInManager.SignOutAsync();
                context.Result = RedirectToAction("Login", "Account", new { area = "" });
                return;
            }
            if (!technician.IsApproved)
            {
                if (context.Controller is DashboardController or ProfileController or SubscriptionController)
                    await next();
                else
                    context.Result = RedirectToAction("PendingApproval", "Dashboard", new { area = "Technician" });
                return;
            }

            var now = DateTime.UtcNow;
            var active = await _context.ProviderSubscriptions.AnyAsync(s =>
                s.Technician != null && s.Technician.UserId == userId &&
                s.IsActive && s.Plan.IsActive && s.Plan.ProviderType == "Technician" && s.StartDate <= now &&
                (s.TrialEndDate >= now || s.PaidUntil >= now));

            var settling = context.Controller is ActiveServicesController or ServiceEstimateController or ServiceCompletionController or EarningsController or HistoryController or NotificationsController;
            var enabled = active || await _context.ProviderSubscriptions.AnyAsync(s => s.TechnicianId == technician.TechnicianId && s.IsActive && s.Plan.IsActive && s.StartDate <= now);
            if (!active && context.Controller is not SubscriptionController && !(settling && enabled))
            {
                context.Result = RedirectToAction("Subscription", "Subscription", new { area = "Technician" });
                return;
            }

            await next();
        }
    }
}
