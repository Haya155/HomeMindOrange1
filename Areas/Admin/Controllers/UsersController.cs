using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using HomeMindOrange1.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly UserManager<ApplicationUser> _users;
        private readonly ApplicationDbContext _db;
        public UsersController(UserManager<ApplicationUser> users, ApplicationDbContext db)
        {
            _users = users;
            _db = db;
        }

        [HttpGet("admin-users")]
        public async Task<IActionResult> Users(string? search, string? type, string? status)
        {
            var rows = new List<AdminUserViewModel>();
            var individuals = await _users.GetUsersInRoleAsync("Individual");
            var companyAdmins = await _users.GetUsersInRoleAsync("CompanyAdmin");

            await AddUsers(rows, companyAdmins, "CompanyAdmin");
            await AddUsers(rows, individuals, "Individual");

            if (!string.IsNullOrWhiteSpace(search))
            {
                rows = rows.Where(row => MatchesSearch(row, search)).ToList();
            }

            if (!string.IsNullOrEmpty(type))
            {
                rows = rows.Where(row => row.Role == type).ToList();
            }

            if (status == "Active")
            {
                rows = rows.Where(row => !row.Suspended).ToList();
            }
            else if (status == "Suspended")
            {
                rows = rows.Where(row => row.Suspended).ToList();
            }

            foreach (var row in rows)
            {
                if (row.Role == "CompanyAdmin")
                {
                    await LoadCompanyDetails(row);
                }
                else
                {
                    await LoadIndividualDetails(row);
                }
            }

            ViewBag.Search = search;
            ViewBag.Type = type;
            ViewBag.Status = status;
            return View(rows.OrderByDescending(r => r.User.CreatedAt).ToList());
        }

        private async Task AddUsers(List<AdminUserViewModel> rows,
            IList<ApplicationUser> users, string role)
        {
            foreach (var user in users)
            {
                if (await _users.IsInRoleAsync(user, "Admin"))
                {
                    continue;
                }

                if (rows.Any(row => row.User.Id == user.Id))
                {
                    continue;
                }

                var row = new AdminUserViewModel();
                row.User = user;
                row.Role = role;
                row.Suspended = await _users.IsLockedOutAsync(user);

                if (role == "CompanyAdmin")
                {
                    row.Company = await _db.Companies.AsNoTracking()
                        .Include(c => c.Locations)
                        .FirstOrDefaultAsync(c => c.UserId == user.Id);
                }

                rows.Add(row);
            }
        }

        private bool MatchesSearch(AdminUserViewModel row, string search)
        {
            if (row.User.FullName.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (row.User.Email != null && row.User.Email.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (row.Company != null && row.Company.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        private async Task LoadIndividualDetails(AdminUserViewModel row)
        {
            row.DeviceCount = await _db.Devices
                .CountAsync(d => d.UserId == row.User.Id);

            row.RequestCount = await _db.ServiceRequests
                .CountAsync(r => r.UserId == row.User.Id);
        }

        private async Task LoadCompanyDetails(AdminUserViewModel row)
        {
            if (row.Company == null)
            {
                return;
            }

            int companyId = row.Company.CompanyId;

            row.DeviceCount = await _db.Devices
                .CountAsync(d => d.CompanyId == companyId);

            row.RequestCount = await _db.ServiceRequests
                .CountAsync(r => r.Device.CompanyId == companyId);

            row.Subscription = await _db.ProviderSubscriptions.AsNoTracking()
                .Include(s => s.Plan)
                .Where(s => s.CompanyId == companyId)
                .OrderByDescending(s => s.StartDate)
                .FirstOrDefaultAsync();
        }

        [HttpPost("admin-users/status")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(string id, bool suspend, string? source = null)
        {
            var user = await _users.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            bool isAdmin = await _users.IsInRoleAsync(user, "Admin");
            bool isIndividual = await _users.IsInRoleAsync(user, "Individual");
            bool isCompanyAdmin = await _users.IsInRoleAsync(user, "CompanyAdmin");

            bool isTechnician = await _users.IsInRoleAsync(user, "Technician");
            bool isAgent = await _users.IsInRoleAsync(user, "ServiceCenter");
            if (isAdmin || (!isIndividual && !isCompanyAdmin && !isTechnician && !isAgent))
            {
                return Forbid();
            }

            var result = await _users.SetLockoutEnabledAsync(user, true);

            if (result.Succeeded)
            {
                if (suspend)
                {
                    result = await _users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
                }
                else
                {
                    result = await _users.SetLockoutEndDateAsync(user, null);
                    if (result.Succeeded)
                    {
                        result = await _users.ResetAccessFailedCountAsync(user);
                    }
                }
            }

            if (result.Succeeded)
            {
                result = await _users.UpdateSecurityStampAsync(user);
            }

            if (!result.Succeeded)
            {
                TempData["UserError"] = "Could not update account status.";
            }

            return source == "agents" ? RedirectToAction("Agents", "Agents") : source == "technicians" ? RedirectToAction("Technicians", "Technicians") : RedirectToAction(nameof(Users));
        }
    }
}
