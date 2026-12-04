using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Technician.Controllers
{
    [Area("Technician")]
    [Authorize(Roles = "Technician")]
    public class ProfileController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(ApplicationDbContext context,
            SignInManager<ApplicationUser> signInManager,
            IWebHostEnvironment environment) : base(context, signInManager)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet("technician-profile")]
        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var technician = await _context.Technicians.Include(t => t.User).Include(t => t.Categories)
                .FirstOrDefaultAsync(t => t.UserId == userId);
            if (technician == null || technician.User == null) return NotFound();

            ViewBag.CompletedServices = await _context.ServiceRequests.CountAsync(r =>
                r.TechnicianId == technician.TechnicianId && r.RequestStatus == "Completed");
            return View(technician);
        }

        [HttpPost("technician-profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(string fullName, string? phoneNumber,
            string? city, int[]? categoryIds, int yearsOfExperience,
            string? serviceArea, bool isAvailable, IFormFile? profilePicture)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var technician = await _context.Technicians.Include(t => t.User).Include(t => t.Categories)
                .FirstOrDefaultAsync(t => t.UserId == userId);
            if (technician == null || technician.User == null) return NotFound();

            var ids = (categoryIds ?? Array.Empty<int>()).Distinct().ToArray();
            var categories = await _context.Categories.Where(c => ids.Contains(c.CategoryId)).OrderBy(c => c.Name).ToListAsync();
            if (ids.Length == 0 || categories.Count != ids.Length)
            {
                TempData["Error"] = "Choose at least one valid specialty.";
                return RedirectToAction(nameof(Profile), new { edit = true });
            }
            if (string.IsNullOrWhiteSpace(fullName) || yearsOfExperience < 0 || yearsOfExperience > 60 || !ModelState.IsValid)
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
                technician.User.ProfilePicturePath = "/uploads/profiles/" + fileName;
            }

            technician.User.FullName = fullName.Trim();
            technician.User.PhoneNumber = phoneNumber;
            technician.User.City = city;
            technician.Specialization = string.Join(", ", categories.Select(c => c.Name));
            foreach (var old in technician.Categories.Where(c => !ids.Contains(c.CategoryId)).ToList())
                _context.TechnicianCategorys.Remove(old);
            foreach (var id in ids.Where(id => !technician.Categories.Any(c => c.CategoryId == id)))
                technician.Categories.Add(new TechnicianCategory { CategoryId = id });
            technician.YearsOfExperience = yearsOfExperience;
            technician.ServiceArea = serviceArea;
            technician.IsAvailable = isAvailable;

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
