using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class ProfileController : CompanyControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(ApplicationDbContext context, IWebHostEnvironment environment) : base(context)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet("company-profile")]
        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Challenge();
            var company = await _context.Companies.Include(c => c.User).Include(c => c.Locations)
                .FirstOrDefaultAsync(c => c.UserId == userId);
            if (company == null) return NotFound();
            var id = company.CompanyId;
            ViewBag.Locations = company.Locations.Count;
            ViewBag.Devices = await _context.Devices.CountAsync(d => d.CompanyId == id);
            ViewBag.Staff = await _context.Technicians.CountAsync(t => t.CompanyId == id);
            ViewBag.Categories = await _context.Devices.Where(d => d.CompanyId == id)
                .Select(d => d.Category.Name).Distinct().ToListAsync();
            var now = DateTime.UtcNow;
            ViewBag.Plan = await _context.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "Company" && p.IsActive);
            ViewBag.Subscription = await _context.ProviderSubscriptions.Where(s => s.CompanyId == id)
                .OrderByDescending(s => s.IsActive && (s.TrialEndDate > now || s.PaidUntil > now))
                .ThenByDescending(s => s.StartDate).FirstOrDefaultAsync();
            return View(company);
        }

        [HttpPost("company-profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(string companyName, string? companyEmail, string? companyPhone,
            string? city, string contactName, string? contactPhone, IFormFile? companyLogo)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Challenge();
            var company = await _context.Companies.Include(c => c.User).FirstOrDefaultAsync(c => c.UserId == userId);
            if (company == null) return NotFound();
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(companyName) || companyName.Length > 200 ||
                string.IsNullOrWhiteSpace(contactName) || contactName.Length > 200 ||
                (companyEmail?.Length ?? 0) > 256 || (!string.IsNullOrWhiteSpace(companyEmail) && !new EmailAddressAttribute().IsValid(companyEmail)) ||
                (companyPhone?.Length ?? 0) > 50 || (contactPhone?.Length ?? 0) > 50 || (city?.Length ?? 0) > 100)
            {
                TempData["Error"] = "Please enter valid profile information.";
                return RedirectToAction(nameof(Profile));
            }
            string? newFile = null;
            if (companyLogo != null)
            {
                var extension = Path.GetExtension(companyLogo.FileName).ToLowerInvariant();
                if (companyLogo.Length < 8 || companyLogo.Length > 5 * 1024 * 1024 ||
                    (extension != ".jpg" && extension != ".jpeg" && extension != ".png"))
                {
                    TempData["Error"] = "Choose a JPG or PNG image up to 5 MB.";
                    return RedirectToAction(nameof(Profile));
                }
                using var stream = companyLogo.OpenReadStream();
                var header = new byte[8];
                await stream.ReadExactlyAsync(header);
                bool png = header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
                bool jpeg = header[0] == 255 && header[1] == 216 && header[2] == 255;
                if (!(extension == ".png" ? png : jpeg))
                {
                    TempData["Error"] = "Invalid image format.";
                    return RedirectToAction(nameof(Profile));
                }
                var folder = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
                Directory.CreateDirectory(folder);
                var fileName = Guid.NewGuid().ToString("N") + extension;
                newFile = Path.Combine(folder, fileName);
                try
                {
                    using var output = System.IO.File.Create(newFile);
                    await companyLogo.CopyToAsync(output);
                }
                catch (IOException)
                {
                    System.IO.File.Delete(newFile);
                    TempData["Error"] = "Unable to save the image.";
                    return RedirectToAction(nameof(Profile));
                }
                company.User.ProfilePicturePath = "/uploads/profiles/" + fileName;
            }
            company.Name = companyName.Trim();
            company.ContactEmail = companyEmail?.Trim();
            company.PhoneNumber = companyPhone?.Trim();
            company.User.FullName = contactName.Trim();
            company.User.City = string.IsNullOrWhiteSpace(city) ? null : city.Trim();
            company.User.PhoneNumber = contactPhone?.Trim();
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                if (newFile != null) System.IO.File.Delete(newFile);
                TempData["Error"] = "Unable to save profile information.";
                return RedirectToAction(nameof(Profile));
            }
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Profile));
        }
    }
}
