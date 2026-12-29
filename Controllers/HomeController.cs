using HomeMindOrange1.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using HomeMindOrange1.Models;

namespace HomeMindOrange1.Controllers
{
    public class HomeController(ApplicationDbContext db) : Controller
    {
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        [Microsoft.AspNetCore.Mvc.IgnoreAntiforgeryToken]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Route("Home/Error")]
        public IActionResult Error()
        {
            Response.StatusCode = 500;
            return View("~/Views/Shared/Error.cshtml", new ErrorViewModel
            {
                RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }

        [HttpGet("")]
        [HttpGet("home")]
        public async Task<IActionResult> Index()
        {
            await LoadPublicPlansAsync();
            return View();
        }

        [HttpGet("login")]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return IsPublicReturnUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToDashboard();
            }

            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : null;

            return View();
        }

        internal static bool IsPublicReturnUrl(string? url) => url is "/" or "/home" or "/about-us" or "/contact-us" or "/home?chat=1";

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

        [HttpGet("about-us")]
        public IActionResult About() => View();

        [HttpGet("contact-us")]
        public IActionResult Contact() => View();

        [HttpPost("contact-us")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(string? fullName, string? email, string? subject, string? message,
            [FromServices] HomeMindOrange1.Services.IEmailService emailService,
            [FromServices] ILogger<HomeController> logger)
        {
            if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 160 ||
                string.IsNullOrWhiteSpace(email) || email.Length > 254 ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email) ||
                string.IsNullOrWhiteSpace(subject) || subject.Length > 120 || subject.Contains('\r') || subject.Contains('\n') ||
                string.IsNullOrWhiteSpace(message) || message.Length > 2000)
            {
                ViewData["ContactError"] = true;
                return View();
            }
            var body = $"<p>Name: {System.Net.WebUtility.HtmlEncode(fullName)}</p><p>Email: {System.Net.WebUtility.HtmlEncode(email)}</p><p>{System.Net.WebUtility.HtmlEncode(message)}</p>";
            db.ContactMessages.Add(new ContactMessage
            {
                FullName = fullName.Trim(),
                Email = email.Trim(),
                Subject = subject.Trim(),
                Message = message.Trim()
            });
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(ex, "Unable to save a contact message.");
                ViewData["ContactError"] = true;
                return View();
            }

            // The admin inbox is the source of truth. Email is an optional notification.
            try
            {
                if (!await emailService.SendAsync("homemindadmin@gmail.com", "HOMEmind contact: " + subject, body))
                    logger.LogWarning("Contact message saved, but the email notification was not sent.");
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Contact message saved, but the email notification failed.");
            }

            TempData["ContactSent"] = true;
            return RedirectToAction(nameof(Contact));
        }

        [HttpGet("services")]
        public IActionResult Services() => View();


        [HttpGet("terms")]
        public async Task<IActionResult> Terms()
        {
            await LoadPublicPlansAsync();
            return View();
        }

        private async Task LoadPublicPlansAsync()
        {
            ViewBag.Plans = await db.ProviderPlans.AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.ProviderPlanId)
                .ToListAsync();
        }
    }
}
