
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HomeMindOrange1.ViewModels;
using Microsoft.EntityFrameworkCore;


namespace HomeMindOrange1.Areas.Individual.Controllers
{
    [Area("Individual")]
    [Authorize(Roles = "Individual")]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(UserManager<ApplicationUser> userManager, ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _context = context;
            _environment = environment;
        }

        [HttpGet("profile")]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            ViewBag.DevicesCount = await _context.Devices
                .CountAsync(d => d.UserId == user.Id);

            return View(user);
        }

        [HttpPost("profile")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(3 * 1024 * 1024)]
        public async Task<IActionResult> Profile(
            string fullName,
            string? phoneNumber,
            IFormFile? profilePicture,
            string? city,
            bool removePicture = false)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            // Validate full name
            if (string.IsNullOrWhiteSpace(fullName) ||
                fullName.Trim().Length > 150)
            {
                ModelState.AddModelError(
                    "fullName",
                    "Full name must be between 1 and 150 characters.");
            }

            // Validate city
            if (city?.Trim().Length > 100)
            {
                ModelState.AddModelError(
                    "city",
                    "City cannot exceed 100 characters.");
            }

            // Validate phone number
            if (!string.IsNullOrWhiteSpace(phoneNumber) &&
                phoneNumber.Trim().Length > 30)
            {
                ModelState.AddModelError(
                    "phoneNumber",
                    "Phone number cannot exceed 30 characters.");
            }

            byte[]? imageBytes = null;
            string? extension = null;

            // ================= IMAGE VALIDATION =================

            if (profilePicture is { Length: > 0 })
            {
                if (profilePicture.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "profilePicture",
                        "Maximum image size is 2 MB.");
                }
                else
                {
                    using var stream = new MemoryStream();

                    await profilePicture.CopyToAsync(stream);

                    imageBytes = stream.ToArray();

                    // Check image signature
                    if (imageBytes.Length >= 3 &&
                        imageBytes[0] == 0xFF &&
                        imageBytes[1] == 0xD8 &&
                        imageBytes[2] == 0xFF)
                    {
                        extension = ".jpg";
                    }
                    else if (imageBytes.Length >= 8 &&
                        imageBytes.AsSpan(0, 8).SequenceEqual(
                            new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                    {
                        extension = ".png";
                    }
                    else if (imageBytes.Length >= 12 &&
                        imageBytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                        imageBytes.AsSpan(8, 4).SequenceEqual("WEBP"u8))
                    {
                        extension = ".webp";
                    }
                    else
                    {
                        ModelState.AddModelError(
                            "profilePicture",
                            "Only valid JPG, PNG or WebP images are allowed.");
                    }
                }
            }

            // ================= VALIDATION ERRORS =================

            if (!ModelState.IsValid)
            {
                ViewBag.DevicesCount = await _context.Devices
                    .CountAsync(d => d.UserId == user.Id);

                return View(user);
            }

            // ================= SAVE PROFILE PICTURE =================

            string? newFilePath = null;
            string? oldPicturePath = user.ProfilePicturePath;

            if (imageBytes != null && extension != null)
            {
                string webRoot = _environment.WebRootPath
                    ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

                string folder = Path.Combine(
                    webRoot,
                    "uploads",
                    "profiles");

                Directory.CreateDirectory(folder);

                string fileName = $"{Guid.NewGuid():N}{extension}";

                string physicalPath = Path.Combine(folder, fileName);

                await System.IO.File.WriteAllBytesAsync(
                    physicalPath,
                    imageBytes);

                newFilePath = $"/uploads/profiles/{fileName}";
            }

            // ================= UPDATE USER =================

            user.FullName = fullName.Trim();

            user.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber)
                ? null
                : phoneNumber.Trim();

            user.City = string.IsNullOrWhiteSpace(city)
                ? null
                : city.Trim();

            if (newFilePath != null)
            {
                user.ProfilePicturePath = newFilePath;
            }
            else if (removePicture)
            {
                user.ProfilePicturePath = null;
            }

            var result = await _userManager.UpdateAsync(user);

            // ================= HANDLE UPDATE ERRORS =================

            if (!result.Succeeded)
            {
                if (newFilePath != null)
                    DeleteOwnedPicture(newFilePath);

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                ViewBag.DevicesCount = await _context.Devices
                    .CountAsync(d => d.UserId == user.Id);

                return View(user);
            }

            // Delete old picture after successful update
            if ((newFilePath != null || removePicture) &&
                oldPicturePath != user.ProfilePicturePath)
            {
                DeleteOwnedPicture(oldPicturePath);
            }

            TempData["Success"] = "Profile updated successfully.";

            return RedirectToAction(nameof(Profile));
        }

        private void DeleteOwnedPicture(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return;

            if (!relativePath.StartsWith(
                "/uploads/profiles/",
                StringComparison.Ordinal))
            {
                return;
            }

            string name = Path.GetFileName(relativePath);

            if (string.IsNullOrWhiteSpace(name) ||
                name != relativePath.Split('/').Last())
            {
                return;
            }

            string webRoot = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

            string fullPath = Path.Combine(
                webRoot,
                "uploads",
                "profiles",
                name);

            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }

        [HttpPost("change-password")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string currentPassword,
            string newPassword,
            string confirmPassword)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                TempData["PasswordError"] = "All password fields are required.";
                return RedirectToAction(nameof(Profile));
            }

            if (newPassword != confirmPassword)
            {
                TempData["PasswordError"] = "New passwords do not match.";
                return RedirectToAction(nameof(Profile));
            }

            var result = await _userManager.ChangePasswordAsync(
                user,
                currentPassword,
                newPassword);

            if (!result.Succeeded)
            {
                TempData["PasswordError"] = string.Join(
                    " ", result.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Profile));
            }

            await HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>().RefreshSignInAsync(user);
            TempData["PasswordSuccess"] = "Password changed successfully.";

            return RedirectToAction(nameof(Profile));
        }
    }
}
