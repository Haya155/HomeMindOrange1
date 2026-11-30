using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers
{
    [Area("ServiceCenter")]
    [Authorize(Roles = "ServiceCenter")]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet("service-center-profile")]
        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var center = await _context.ServiceCenters.Include(t => t.User)
                .Include(t => t.Brands).ThenInclude(b => b.Manufacturer)
                .FirstOrDefaultAsync(t => t.UserId == userId);
            if (center == null) return NotFound();

            ViewBag.Staff = await _context.Technicians.CountAsync(t => t.ServiceCenterId == center.ServiceCenterId);
            var now = DateTime.UtcNow;
            ViewBag.Plan = await _context.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "ServiceCenter" && p.IsActive);
            ViewBag.Subscription = await _context.ProviderSubscriptions.Where(x => x.ServiceCenterId == center.ServiceCenterId)
                .OrderByDescending(x => x.IsActive && (x.TrialEndDate >= now || x.PaidUntil >= now))
                .ThenByDescending(x => x.StartDate).FirstOrDefaultAsync();
            return View(center);
        }

        [HttpPost("service-center-profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(string name, string? phoneNumber,
            string? city, string? address, IFormFile? profilePicture)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var center = await _context.ServiceCenters.Include(t => t.User)
                .Include(t => t.Brands).ThenInclude(b => b.Manufacturer)
                .FirstOrDefaultAsync(t => t.UserId == userId);
            if (center == null) return NotFound();

            if (string.IsNullOrWhiteSpace(name) || name.Length > 200 || (phoneNumber?.Length ?? 0) > 50 || (city?.Length ?? 0) > 100 || (address?.Length ?? 0) > 500 || !ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid profile information.";
                return RedirectToAction(nameof(Profile), new { edit = true });
            }

            string? newFile = null;
            if (profilePicture != null)
            {
                var extension = Path.GetExtension(profilePicture.FileName).ToLowerInvariant();
                if (profilePicture.Length < 8 || profilePicture.Length > 5 * 1024 * 1024 ||
                    (extension != ".jpg" && extension != ".jpeg" && extension != ".png"))
                {
                    TempData["Error"] = "Choose a JPG or PNG image up to 5 MB.";
                    return RedirectToAction(nameof(Profile), new { edit = true });
                }

                using var stream = profilePicture.OpenReadStream();
                var header = new byte[8];
                await stream.ReadExactlyAsync(header);
                bool png = header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
                bool jpeg = header[0] == 255 && header[1] == 216 && header[2] == 255;
                if (!(extension == ".png" ? png : jpeg))
                {
                    TempData["Error"] = "Invalid image format.";
                    return RedirectToAction(nameof(Profile), new { edit = true });
                }

                var folder = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
                Directory.CreateDirectory(folder);
                var fileName = Guid.NewGuid().ToString("N") + extension;
                newFile = Path.Combine(folder, fileName);
                try
                {
                    using var output = System.IO.File.Create(newFile);
                    await profilePicture.CopyToAsync(output);
                }
                catch (IOException)
                {
                    System.IO.File.Delete(newFile);
                    TempData["Error"] = "Unable to save the image.";
                    return RedirectToAction(nameof(Profile), new { edit = true });
                }
                center.User.ProfilePicturePath = "/uploads/profiles/" + fileName;
            }

            center.Name = name.Trim();
            center.User.FullName = center.Name;
            center.PhoneNumber = phoneNumber;
            center.User.PhoneNumber = phoneNumber;
            center.User.City = city;
            center.Address = address;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                if (newFile != null) System.IO.File.Delete(newFile);
                TempData["Error"] = "Unable to save profile changes.";
                return RedirectToAction(nameof(Profile), new { edit = true });
            }
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Profile));
        }
    }
}
