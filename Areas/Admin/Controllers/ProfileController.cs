using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using HomeMindOrange1.Models;

namespace HomeMindOrange1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _users;
        private readonly SignInManager<ApplicationUser> _signIn;
        public ProfileController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
        {
            _users = users;
            _signIn = signIn;
        }
        [HttpGet("admin-profile")]
        public async Task<IActionResult> Profile()
        {
            var user = await _users.GetUserAsync(User);
            if (user == null) return Challenge();
            return View(user);
        }
        [HttpPost("admin-profile/save")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(string fullName, string? phone, string? city, [FromServices] AuditLogService audit)
        {
            var user = await _users.GetUserAsync(User);
            if (user == null) return Challenge();
            if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 150 || (phone?.Length ?? 0) > 30 || (city?.Length ?? 0) > 100)
            {
                TempData["Error"] = "Please enter valid profile details.";
                return RedirectToAction(nameof(Profile));
            }
            user.FullName = fullName.Trim();
            user.PhoneNumber = phone;
            user.City = city;
            var result = await _users.UpdateAsync(user);
            await audit.RecordOutcomeAsync(User, "AdminProfileUpdated", "User", user.Id, "Admin profile update result.", success: result.Succeeded);
            if (result.Succeeded)
            {
                await _signIn.RefreshSignInAsync(user);
                TempData["Success"] = "Profile updated.";
            }
            else TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Profile));
        }
        [HttpPost("admin-profile/password")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Password(string currentPassword, string newPassword, string confirmPassword, [FromServices] AuditLogService audit)
        {
            var user = await _users.GetUserAsync(User);
            if (user == null) return Challenge();
            if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword) || newPassword != confirmPassword)
            {
                TempData["Error"] = "Enter your current password and matching new passwords.";
                return RedirectToAction(nameof(Profile));
            }
            var result = await _users.ChangePasswordAsync(user, currentPassword, newPassword);
            await audit.RecordOutcomeAsync(User, "AdminPasswordChanged", "User", user.Id, "Admin password change result.", success: result.Succeeded);
            if (result.Succeeded)
            {
                await _signIn.RefreshSignInAsync(user);
                TempData["Success"] = "Password changed.";
            }
            else TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Profile));
        }
    }
}
