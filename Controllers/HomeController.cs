using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Controllers
{
    public class HomeController : Controller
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
        public IActionResult ProviderPlans() => View();

        [HttpGet("services")]
        public IActionResult Services() => View();

        [HttpGet("technician-commission-policy")]
        public IActionResult TechnicianCommissionPolicy() => View();

        [HttpGet("terms")]
        public IActionResult Terms() => View();
    }
}