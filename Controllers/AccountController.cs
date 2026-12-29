using Microsoft.AspNetCore.Http;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using HomeMindOrange1.Services;

namespace HomeMindOrange1.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AccountController> _logger;
        private readonly IEmailService _email;
        private readonly IConfiguration _config;
        private static readonly ConcurrentDictionary<string, DateTime> _lastConfirmationMail = new();
        private static readonly ConcurrentDictionary<string, DateTime> _lastPasswordResetMail = new();

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context,
            ILogger<AccountController> logger,
            IEmailService email,
            IConfiguration config)
        {
            _email = email;
            _config = config;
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
                return HomeController.IsPublicReturnUrl(returnUrl) ? LocalRedirect(returnUrl!) : LocalRedirect(GetDashboardUrl(new[] { "Individual", "Technician", "CompanyAdmin", "ServiceCenter", "Admin" }.FirstOrDefault(User.IsInRole) ?? ""));
            }

            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : null;
            ViewData["LoginNotice"] = TempData["LoginNotice"];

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


            // 1) Check email + password FIRST, so we never reveal which emails exist
            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null)
                return LoginError("Invalid email or password.");

            var result = await _signInManager.CheckPasswordSignInAsync(
                user, model.Password, lockoutOnFailure: true);

            if (result.IsNotAllowed)
            {
                if (!user.EmailConfirmed &&
                    await _userManager.CheckPasswordAsync(user, model.Password))
                {
                    ViewData["NeedsConfirmation"] = user.Email;

                    return LoginError(
                        "Please confirm your email first.");
                }

                return LoginError("Invalid email or password.");
            }

            // Never issue a cookie for Failed, LockedOut or any other unsuccessful result.
            if (!result.Succeeded)
                return LoginError("Invalid email or password, or this account is unavailable.");
            if (await _userManager.GetTwoFactorEnabledAsync(user))
                return LoginError("This account requires two-factor authentication. Contact support to complete sign-in.");

            // 1b) The email must be confirmed before anyone can sign in
            if (!user.EmailConfirmed)
            {
                ViewData["NeedsConfirmation"] = user.Email;
                return LoginError("Please confirm your email first. We sent you a confirmation link.");
            }

            // 2) No account type is posted anymore: detect it from the account's own roles
            if (selectedRole == null)
            {
                foreach (var candidate in new[] { "Admin", "CompanyAdmin", "ServiceCenter", "Technician", "Individual" })
                {
                    if (await _userManager.IsInRoleAsync(user, candidate)) { selectedRole = candidate; break; }
                }
                if (selectedRole == null)
                    return LoginError("This account has no account type assigned.");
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

            if (selectedRole == "ServiceCenter" && !await _context.ServiceCenters.AnyAsync(c => c.UserId == user.Id && (!c.IsRejected || c.RequiresVerification)))
                return LoginError("Service center account is unavailable or rejected.");

            HttpContext.Session.Remove("HOMEmind.AIChatSession");
            await _signInManager.SignInAsync(user, model.RememberMe);

            string dashboardUrl = GetDashboardUrl(selectedRole);

            if (HomeController.IsPublicReturnUrl(returnUrl)) return LocalRedirect(returnUrl!);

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
        [RequestSizeLimit(75 * 1024 * 1024)]
        public async Task<IActionResult> Register(
            RegisterViewModel model,
            string? accountType,
            bool acceptTerms,
            int[]? categoryIds,
            string? serviceArea,
            int? yearsOfExperience,
            string? centerName,
            int[]? authorizedBrandIds,
            string? agentServiceArea,
            string? companyName,
            IFormFile? registrationDocument, IFormFile? authorizationDocument, IFormFile? licenseDocument)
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

            var brandIds = (authorizedBrandIds ?? Array.Empty<int>()).Distinct().ToArray();
            var manufacturers = await _context.Manufacturers.Where(m => brandIds.Contains(m.ManufacturerId)).ToListAsync();
            if (registrationRole == "ServiceCenter")
            {
                if (string.IsNullOrWhiteSpace(centerName))
                    return ShowError("Please enter the agent name.");

                if (brandIds.Length == 0 || brandIds.Length > 10 || manufacturers.Count != brandIds.Length)
                    return ShowError("Please enter the authorized brand.");

                if (string.IsNullOrWhiteSpace(agentServiceArea))
                    return ShowError("Please enter the service area.");
            }

            if (registrationRole == "CompanyAdmin" && (string.IsNullOrWhiteSpace(companyName) || companyName.Length > 200))
                return ShowError("Please enter the company name.");

            var documents = new List<BusinessVerificationDocument>();
            if (registrationRole == "CompanyAdmin")
            {
                if (string.IsNullOrWhiteSpace(model.BusinessRegistrationNumber) || string.IsNullOrWhiteSpace(model.AuthorizedRepresentative) || string.IsNullOrWhiteSpace(model.RepresentativeJobTitle) || string.IsNullOrWhiteSpace(model.BusinessType))
                    return ShowError("Complete the company and representative details.");
            }
            if (registrationRole == "ServiceCenter")
            {
                if (string.IsNullOrWhiteSpace(model.BusinessRegistrationNumber) || string.IsNullOrWhiteSpace(model.AuthorizedRepresentative) || string.IsNullOrWhiteSpace(model.RepresentativeJobTitle))
                    return ShowError("Complete the business registration and representative details.");
                if (registrationRole == "ServiceCenter" && string.IsNullOrWhiteSpace(model.BusinessLicenseNumber))
                    return ShowError("Enter the business license number.");
                var uploads = new List<(string Kind, IFormFile? File)> { ("BusinessRegistration", registrationDocument), ("RepresentativeAuthorization", authorizationDocument) };
                if (registrationRole == "ServiceCenter") { uploads.Add(("BusinessLicense", licenseDocument)); foreach (var id in brandIds) { var file = Request.Form.Files.GetFile($"brandDocument_{id}"); uploads.Add(($"BrandAuthorization:{id}", file)); } }
                foreach (var upload in uploads)
                {
                    var file = upload.File;
                    if (file == null || file.Length <= 0 || file.Length > 5 * 1024 * 1024)
                        return ShowError("Each required document must be between 1 byte and 5 MB.");
                    using var stream = new MemoryStream();
                    await file.CopyToAsync(stream);
                    var bytes = stream.ToArray();
                    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var mime = ext switch {
                        ".pdf" when bytes.AsSpan().StartsWith("%PDF-"u8) => "application/pdf",
                        ".png" when bytes.AsSpan().StartsWith(new byte[] {137,80,78,71,13,10,26,10}) => "image/png",
                        ".jpg" or ".jpeg" when bytes.AsSpan().StartsWith(new byte[] {255,216,255}) => "image/jpeg",
                        _ => null
                    };
                    if (mime == null) return ShowError("Upload valid PDF, JPG or PNG documents only.");
                    var name = Path.GetFileName(file.FileName);
                    documents.Add(new BusinessVerificationDocument { Kind = upload.Kind.Split(':')[0], ManufacturerId = upload.Kind.StartsWith("BrandAuthorization:") ? int.Parse(upload.Kind.Split(':')[1]) : null, FileName = name.Length > 255 ? name[..255] : name, ContentType = mime, Content = bytes });
                }
            }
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
                        RequiresVerification = false,
                        IsApproved = true,
                        ContactEmail = user.Email,
                        BusinessRegistrationNumber = model.BusinessRegistrationNumber?.Trim(),
                        AuthorizedRepresentative = model.AuthorizedRepresentative?.Trim(),
                        RepresentativeJobTitle = model.RepresentativeJobTitle?.Trim(),
                        BusinessType = model.BusinessType?.Trim(),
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

                    // The first technician trial starts only after admin approval.
                }

                if (registrationRole == "ServiceCenter")
                {
                    var center = new ServiceCenter
                    {
                        Name = centerName!.Trim(),
                        RequiresVerification = true,
                        Address = agentServiceArea!.Trim(),
                        BusinessRegistrationNumber = model.BusinessRegistrationNumber?.Trim(),
                        BusinessLicenseNumber = model.BusinessLicenseNumber?.Trim(),
                        AuthorizedRepresentative = model.AuthorizedRepresentative?.Trim(),
                        RepresentativeJobTitle = model.RepresentativeJobTitle?.Trim(),
                        UserId = user.Id
                    };

                    foreach (var manufacturer in manufacturers)
                        center.Brands.Add(new ServiceCenterBrand { ManufacturerId = manufacturer.ManufacturerId });

                    _context.ServiceCenters.Add(center);
                    await _context.SaveChangesAsync();

                    foreach (var document in documents) { document.ServiceCenterId = center.ServiceCenterId;  }
                    _context.BusinessVerificationDocuments.AddRange(documents);
                    await _context.SaveChangesAsync();
                    // Trial starts after approval.
                }

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Registration failed for {AccountType}", accountType);

                return ShowError("Registration failed. Please try again.");
            }

            // The account stays locked until the owner opens the link we email to them.
            var sent = await SendConfirmationEmailAsync(user);
            TempData["LoginNotice"] = sent
                ? "Account created. We sent a confirmation link to " + user.Email + ". Open it, then sign in."
                : "Account created, but we could not send the confirmation email. Sign in to request a new one.";
            return LocalRedirect("/login");
        }

        // ==========================================
        // EMAIL CONFIRMATION
        // ==========================================

        [HttpGet("confirm-email")]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
        {
            var user = string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token)
                ? null : await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["LoginNotice"] = "This confirmation link is not valid.";
                return LocalRedirect("/login");
            }
            if (user.EmailConfirmed)
            {
                TempData["LoginNotice"] = "Your email is already confirmed. You can sign in.";
                return LocalRedirect("/login");
            }
            var result = await _userManager.ConfirmEmailAsync(user, token);
            TempData["LoginNotice"] = result.Succeeded
                ? "Email confirmed. You can sign in now."
                : "This confirmation link is invalid or expired. Sign in to request a new one.";
            return LocalRedirect("/login");
        }

        [HttpPost("resend-confirmation")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmation(string? resendEmail)
        {
            // Same answer whether or not the email exists, so nobody can probe which emails are registered.
            const string answer = "If this account exists and is not confirmed yet, we sent a new confirmation link.";
            var clean = resendEmail?.Trim();
            if (!string.IsNullOrEmpty(clean))
            {
                var key = clean.ToLowerInvariant();
                var now = DateTime.UtcNow;
                var tooSoon = _lastConfirmationMail.TryGetValue(key, out var last) && now - last < TimeSpan.FromMinutes(1);
                if (!tooSoon)
                {
                    _lastConfirmationMail[key] = now;
                    var user = await _userManager.FindByEmailAsync(clean);
                    if (user != null && !user.EmailConfirmed) await SendConfirmationEmailAsync(user);
                }
            }
            TempData["LoginNotice"] = answer;
            return LocalRedirect("/login");
        }

        private async Task<bool> SendConfirmationEmailAsync(ApplicationUser user)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var path = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, token }) ?? "/confirm-email";
            // Prefer a fixed site address from settings; the Host header can be faked by a visitor.
            var baseUrl = _config["App:BaseUrl"] ?? _config["Authentication:PublicOrigin"];
            var link = !string.IsNullOrWhiteSpace(baseUrl)
                ? baseUrl.TrimEnd('/') + path
                : $"{Request.Scheme}://{Request.Host}{path}";
            var name = System.Net.WebUtility.HtmlEncode(user.FullName);
            var body = $"<p>Hello {name},</p><p>Welcome to HOMEmind. Please confirm your email to activate your account:</p>" +
                       $"<p><a href=\"{link}\">Confirm my email</a></p>" +
                       "<p>The link works for 24 hours. If you did not create this account, ignore this message.</p>";
            return await _email.SendAsync(user.Email!, "Confirm your HOMEmind email", body);
        }


        // ==========================================
        // FORGOT PASSWORD
        // ==========================================

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string? email)
        {
            // Always show the same response to avoid revealing whether an account exists.
            const string message = "If this email has a confirmed account, we sent a password reset link.";
            var cleanEmail = email?.Trim();

            if (!string.IsNullOrWhiteSpace(cleanEmail) && new EmailAddressAttribute().IsValid(cleanEmail))
            {
                var key = cleanEmail.ToLowerInvariant();
                var now = DateTime.UtcNow;
                var tooSoon = _lastPasswordResetMail.TryGetValue(key, out var last)
                    && now - last < TimeSpan.FromMinutes(1);

                if (!tooSoon)
                {
                    _lastPasswordResetMail[key] = now;
                    var user = await _userManager.FindByEmailAsync(cleanEmail);

                    // Only confirmed accounts can receive a password reset link.
                    if (user != null && user.EmailConfirmed)
                    {
                        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                        var path = Url.Action("ResetPassword", "Account",
                            new { userId = user.Id, token });

                        var baseUrl = _config["App:BaseUrl"] ?? _config["Authentication:PublicOrigin"];
                        var link = !string.IsNullOrWhiteSpace(baseUrl)
                            ? baseUrl.TrimEnd('/') + path
                            : $"{Request.Scheme}://{Request.Host}{path}";

                        var safeName = System.Net.WebUtility.HtmlEncode(user.FullName);
                        var body = $"<p>Hello {safeName},</p>" +
                                   "<p>We received a request to reset your HOMEmind password.</p>" +
                                   $"<p><a href=\"{link}\">Reset my password</a></p>" +
                                   "<p>This link can only be used once. If you did not request this, you can ignore this email.</p>";

                        var sent = await _email.SendAsync(user.Email!, "Reset your HOMEmind password", body);
                        if (!sent)
                            _logger.LogError("Password reset email could not be sent for user {UserId}", user.Id);
                    }
                }
            }

            ViewData["ForgotPasswordMessage"] = message;
            return View("~/Views/Home/ForgotPassword.cshtml");
        }

        [HttpGet("reset-password")]
        [AllowAnonymous]
        public IActionResult ResetPassword(string? userId, string? token)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
                ViewData["ResetPasswordError"] = "This password reset link is invalid or incomplete.";

            ViewData["UserId"] = userId;
            ViewData["Token"] = token;
            return View("~/Views/Home/ResetPassword.cshtml");
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            string? userId, string? token, string? password, string? confirmPassword)
        {
            ViewData["UserId"] = userId;
            ViewData["Token"] = token;

            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                ViewData["ResetPasswordError"] = "This password reset link is invalid or incomplete.";
                return View("~/Views/Home/ResetPassword.cshtml");
            }

            if (string.IsNullOrWhiteSpace(password) || password != confirmPassword)
            {
                ViewData["ResetPasswordError"] = "Please enter matching passwords.";
                return View("~/Views/Home/ResetPassword.cshtml");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                ViewData["ResetPasswordError"] = "This password reset link is invalid or has expired.";
                return View("~/Views/Home/ResetPassword.cshtml");
            }

            var result = await _userManager.ResetPasswordAsync(user, token, password);
            if (!result.Succeeded)
            {
                ViewData["ResetPasswordError"] = string.Join(" ", result.Errors.Select(e => e.Description));
                return View("~/Views/Home/ResetPassword.cshtml");
            }

            TempData["LoginNotice"] = "Your password has been reset successfully. You can sign in now.";
            return LocalRedirect("/login");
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