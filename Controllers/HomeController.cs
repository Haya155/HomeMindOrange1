using HomeMindOrange1.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Controllers
{
    public class HomeController(ApplicationDbContext db) : Controller
    {
        [HttpGet("")]
        [HttpGet("home")]
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToDashboard();
            }

            return View();
        }

        [HttpGet("login")]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToDashboard();
            }

            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : null;

            return View();
        }

        private IActionResult RedirectToDashboard()
        {
            if (User.IsInRole("Individual"))
                return LocalRedirect("/dashboard");

            if (User.IsInRole("Technician"))
                return LocalRedirect("/technician-dashboard");

            if (User.IsInRole("CompanyAdmin"))
                return LocalRedirect("/company-dashboard");

            if (User.IsInRole("ServiceCenter"))
                return LocalRedirect("/service-center-dashboard");

            if (User.IsInRole("Admin"))
                return LocalRedirect("/admin-dashboard");

            return View("Index");
        }

        [HttpGet("company-plans")]
        public IActionResult CompanyPlans() => View();

        [HttpGet("company-subscription-policy")]
        public IActionResult CompanySubscriptionPolicy() => View();

        [HttpGet("forgot-password")]
        public IActionResult ForgotPassword() => View();

        [HttpGet("privacy-policy")]
        public IActionResult PrivacyPolicy() => View();

        [HttpGet("provider-plans")]
        public async Task<IActionResult> ProviderPlans()
        {
            if (User.Identity?.IsAuthenticated != true) return Challenge();
            if (User.IsInRole("CompanyAdmin")) return LocalRedirect("/company-subscription");
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (uid == null) return Forbid();
            var technician = User.IsInRole("Technician");
            if (!technician && !User.IsInRole("ServiceCenter")) return Forbid();
            var type = technician ? "Technician" : "ServiceCenter";
            if (technician && !await db.Technicians.AnyAsync(t => t.UserId == uid && !t.IsRejected)) return Forbid();
            var now = DateTime.UtcNow;
            var rows = await db.ProviderSubscriptions.AsNoTracking().Include(s => s.Plan)
                .Where(s => s.Plan.ProviderType == type && (technician
                    ? s.Technician != null && s.Technician.UserId == uid
                    : s.ServiceCenter != null && s.ServiceCenter.UserId == uid))
                .OrderByDescending(s => s.StartDate).ToListAsync();
            var active = rows.FirstOrDefault(s => s.IsActive && s.Plan.IsActive && s.StartDate <= now && (s.TrialEndDate >= now || s.PaidUntil >= now));
            ViewBag.Plan = active?.Plan ?? await db.ProviderPlans.AsNoTracking().FirstOrDefaultAsync(p => p.ProviderType == type && p.IsActive);
            ViewBag.Active = active;
            ViewBag.Current = active ?? rows.FirstOrDefault();
            ViewBag.Technician = technician;
            return View();
        }

        [HttpGet("services")]
        public IActionResult Services() => View();


        [HttpGet("terms")]
        public IActionResult Terms() => View();
    }
}
