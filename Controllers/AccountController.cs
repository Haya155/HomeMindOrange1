using Microsoft.AspNetCore.Http;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace HomeMindOrange1.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return LocalRedirect("/");
            }

            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : null;

            return View("~/Views/Home/Login.cshtml");
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? role, string? returnUrl)
        {
            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            ViewData["LoginRole"] = role?.Trim().ToLowerInvariant();

            IActionResult LoginError(string message)
            {
                ViewData["LoginError"] = message;
                return View("~/Views/Home/Login.cshtml");
            }

            if (!ModelState.IsValid)
                return LoginError("Please enter a valid email and password.");

            var selectedRole = role?.Trim().ToLowerInvariant() switch
            {
                "individual" => "Individual",
                "technician" => "Technician",
                "company" => "CompanyAdmin",
                "service-center" => "ServiceCenter",
                "admin" => "Admin",
                _ => null
            };

            if (selectedRole == null)
                return LoginError("Please select an account type.");

            // 1) Check email + password FIRST, so we never reveal which emails exist
            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null)
                return LoginError("Invalid email or password.");

            var result = await _signInManager.CheckPasswordSignInAsync(
                user, model.Password, lockoutOnFailure: true);

            if (!result.Succeeded)
            {
                if (result.IsLockedOut)
                    return LoginError("Account temporarily locked. Try later.");

                if (result.IsNotAllowed)
                    return LoginError("This account is not allowed to sign in.");

                return LoginError("Invalid email or password.");
            }

            // 2) Password is correct, now check the selected account type
            if (!await _userManager.IsInRoleAsync(user, selectedRole))
                return LoginError("This account does not belong to the selected account type.");

            // 3) Technicians must be approved by the admin
            if (selectedRole == "Technician")
            {
                var technician = await _context.Technicians
                    .FirstOrDefaultAsync(t => t.UserId == user.Id);

                if (technician == null)
                    return LoginError("Technician profile not found.");

                if (technician.IsRejected)
                    return LoginError(
                        "Your technician registration was rejected by the admin.");


            }

            if (selectedRole == "ServiceCenter" && !await _context.ServiceCenters.AnyAsync(c => c.UserId == user.Id && !c.IsRejected))
                return LoginError("Service center account is unavailable or rejected.");

            HttpContext.Session.Remove("HOMEmind.AIChatSession");
            await _signInManager.SignInAsync(user, model.RememberMe);

            string dashboardUrl = GetDashboardUrl(selectedRole);

            if (Url.IsLocalUrl(returnUrl) &&
                returnUrl.StartsWith(dashboardUrl, StringComparison.OrdinalIgnoreCase) &&
                (returnUrl.Length == dashboardUrl.Length ||
                 returnUrl[dashboardUrl.Length] == '/' ||
                 returnUrl[dashboardUrl.Length] == '?'))
            {
                return LocalRedirect(returnUrl);
            }

            return LocalRedirect(dashboardUrl);
        }

        // ==========================================
        // REGISTER
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register(string? type = null)
        {
            ViewData["ShowSignup"] = true;
            ViewData["AccountType"] = type;
            return View("~/Views/Home/Login.cshtml");
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model,
            string? accountType,
            bool acceptTerms,
            int[]? categoryIds,
            string? serviceArea,
            int? yearsOfExperience,
            string? centerName,
            string? authorizedBrand,
            string? agentServiceArea,
            string? companyName)
        {
            ViewData["ShowSignup"] = true;
            ViewData["AccountType"] = accountType;
            var selectedIds = (categoryIds ?? Array.Empty<int>()).Distinct().ToArray();
            ViewData["SelectedCategoryIds"] = selectedIds;
            var specialties = await _context.Categories.Where(c => selectedIds.Contains(c.CategoryId)).OrderBy(c => c.Name).ToListAsync();

            IActionResult ShowError(string message)
            {
                ViewData["ShowSignup"] = true;
                ViewData["AccountType"] = accountType;
                ViewData["RegisterError"] = message;
                return View("~/Views/Home/Login.cshtml");
            }

            // Admin cannot register publicly
            string? registrationRole = accountType?.Trim().ToLowerInvariant() switch
            {
                "individual" => "Individual",
                "technician" => "Technician",
                "company" => "CompanyAdmin",
                "service-center" => "ServiceCenter",
                _ => null
            };

            if (registrationRole == null)
                return ShowError("Please select a valid account type.");

            if (!acceptTerms)
                return ShowError("Please accept the terms.");

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage);

                return ShowError(string.Join(" ", errors));
            }

            // ---- Role specific validation ----

            if (registrationRole == "Technician")
            {
                if (selectedIds.Length == 0 || specialties.Count != selectedIds.Length)
                    return ShowError("Choose at least one valid specialty.");
                var technicianModel = new TechnicianRegisterViewModel
                {
                    FullName = model.FullName,
                    Email = model.Email,
                    Password = model.Password,
                    ConfirmPassword = model.ConfirmPassword,
                    Specialty = string.Join(", ", specialties.Select(c => c.Name)),
                    ServiceArea = serviceArea ?? "",
                    YearsOfExperience = yearsOfExperience
                };

                var validationResults = new List<ValidationResult>();

                if (!Validator.TryValidateObject(
                        technicianModel,
                        new ValidationContext(technicianModel),
                        validationResults,
                        validateAllProperties: true))
                {
                    return ShowError(string.Join(" ",
                        validationResults.Select(e => e.ErrorMessage)));
                }
            }

            if (registrationRole == "ServiceCenter")
            {
                if (string.IsNullOrWhiteSpace(centerName))
                    return ShowError("Please enter the agent name.");

                if (string.IsNullOrWhiteSpace(authorizedBrand))
                    return ShowError("Please enter the authorized brand.");

                if (string.IsNullOrWhiteSpace(agentServiceArea))
                    return ShowError("Please enter the service area.");
            }

            if (registrationRole == "CompanyAdmin" && (string.IsNullOrWhiteSpace(companyName) || companyName.Length > 200))
                return ShowError("Please enter the company name.");

            // ---- Check email ----

            string email = model.Email.Trim();

            if (await _userManager.FindByEmailAsync(email) != null)
                return ShowError("This email is already registered.");

            var user = new ApplicationUser
            {
                FullName = model.FullName.Trim(),
                Email = email,
                CreatedAt = DateTime.UtcNow,
                UserName = email
            };

            // ---- Everything in one transaction ----

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var result = await _userManager.CreateAsync(user, model.Password);

                if (!result.Succeeded)
                    return ShowError(string.Join(" ", result.Errors.Select(e => e.Description)));

                var roleResult = await _userManager.AddToRoleAsync(user, registrationRole);

                if (!roleResult.Succeeded)
                    return ShowError(string.Join(" ", roleResult.Errors.Select(e => e.Description)));

                if (registrationRole == "CompanyAdmin")
                {
                    var company = new Company
                    {
                        Name = companyName!.Trim(),
                        ContactEmail = user.Email,
                        UserId = user.Id
                    };

                    company.Locations.Add(new CompanyLocation { Name = "Main Branch" });
                    _context.Companies.Add(company);
                    await _context.SaveChangesAsync();
                    await AddSubscriptionAsync("Company", companyId: company.CompanyId);
                }

                if (registrationRole == "Technician")
                {
                    var technician = new Technician
                    {
                        UserId = user.Id,
                        TechnicianType = "Independent",
                        Specialization = string.Join(", ", specialties.Select(c => c.Name)),
                        Categories = selectedIds.Select(id => new TechnicianCategory { CategoryId = id }).ToList(),
                        ServiceArea = serviceArea!.Trim(),
                        YearsOfExperience = yearsOfExperience!.Value,
                        IsAvailable = true,
                        IsApproved = false
                    };

                    _context.Technicians.Add(technician);
                    await _context.SaveChangesAsync();

                    await AddSubscriptionAsync("Technician", technicianId: technician.TechnicianId);
                }

                if (registrationRole == "ServiceCenter")
                {
                    string brandName = authorizedBrand!.Trim();

                    var manufacturer = await _context.Manufacturers
                        .FirstOrDefaultAsync(m => m.Name == brandName)
                        ?? new Manufacturer { Name = brandName };

                    var center = new ServiceCenter
                    {
                        Name = centerName!.Trim(),
                        Address = agentServiceArea!.Trim(),
                        UserId = user.Id
                    };

                    center.Brands.Add(new ServiceCenterBrand { Manufacturer = manufacturer });

                    _context.ServiceCenters.Add(center);
                    await _context.SaveChangesAsync();

                    await AddSubscriptionAsync("ServiceCenter", serviceCenterId: center.ServiceCenterId);
                }

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Registration failed for {AccountType}", accountType);

                return ShowError("Registration failed. Please try again.");
            }

            HttpContext.Session.Remove("HOMEmind.AIChatSession");
            await _signInManager.SignInAsync(user, isPersistent: false);

            return LocalRedirect(GetDashboardUrl(registrationRole));
        }

        // ==========================================
        // LOGOUT
        // ==========================================

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Remove("HOMEmind.AIChatSession");
            await _signInManager.SignOutAsync();
            return Redirect("/");
        }

        // ==========================================
        // HELPERS
        // ==========================================

        // Creates the trial subscription (plans are seeded in Program.cs)
        private async Task AddSubscriptionAsync(
            string providerType, int? technicianId = null, int? serviceCenterId = null, int? companyId = null)
        {
            var plan = await _context.ProviderPlans
                .FirstAsync(p => p.ProviderType == providerType && p.IsActive);

            var now = DateTime.UtcNow;

            _context.ProviderSubscriptions.Add(new ProviderSubscription
            {
                ProviderPlanId = plan.ProviderPlanId,
                TechnicianId = technicianId,
                ServiceCenterId = serviceCenterId,
                CompanyId = companyId,
                StartDate = now,
                TrialEndDate = now.AddDays(plan.TrialDays),
                PaidUntil = null,
                IsActive = true
            });

            await _context.SaveChangesAsync();
        }

        private static string GetDashboardUrl(string role)
        {
            return role switch
            {
                "Individual" => "/dashboard",
                "Technician" => "/technician-dashboard",
                "CompanyAdmin" => "/company-dashboard",
                "ServiceCenter" => "/service-center-dashboard",
                "Admin" => "/admin-dashboard",
                _ => "/"
            };
        }
    }
}