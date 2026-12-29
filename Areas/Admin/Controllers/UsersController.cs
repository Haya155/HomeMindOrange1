using HomeMindOrange1.Areas.Admin.Infrastructure;
using HomeMindOrange1.Services;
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
        public async Task<IActionResult> Users(string? search, string? type, string? status, int pageNumber = 1)
        {
            type = type == "CompanyAdmin" ? "CompanyAdmin" : "Individual";
            var role = await _db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Name == type);
            var adminRole = await _db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Name == "Admin");
            var roleId = role?.Id ?? "";
            var adminId = adminRole?.Id ?? "";
            var query = _db.Users.AsNoTracking().Where(u =>
                _db.UserRoles.Any(r => r.UserId == u.Id && r.RoleId == roleId) &&
                !_db.UserRoles.Any(r => r.UserId == u.Id && r.RoleId == adminId));
            // Company takes precedence for accounts with both customer roles, as before.
            if (type == "Individual")
            {
                var companyRole = await _db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Name == "CompanyAdmin");
                var companyRoleId = companyRole?.Id ?? "";
                query = query.Where(u => !_db.UserRoles.Any(r => r.UserId == u.Id && r.RoleId == companyRoleId));
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToUpper();
                query = query.Where(u => u.FullName.ToUpper().Contains(term) || (u.Email ?? "").ToUpper().Contains(term) ||
                    _db.Companies.Any(c => c.UserId == u.Id && c.Name.ToUpper().Contains(term)));
            }
            var now = DateTimeOffset.UtcNow;
            if (status == "Active") query = query.Where(u => !u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd <= now);
            else if (status == "Suspended") query = query.Where(u => u.LockoutEnabled && u.LockoutEnd > now);
            var paged = await this.PageAsync(query.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.Id), pageNumber);
            var users = await paged.ToListAsync();
            var rows = new List<AdminUserViewModel>();
            await AddUsers(rows, users, type);
            foreach (var row in rows)
            {
                if (row.Role == "CompanyAdmin") await LoadCompanyDetails(row);
                else await LoadIndividualDetails(row);
            }
            ViewBag.Search = search;
            ViewBag.Type = type;
            ViewBag.Status = status;
            return View(rows);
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

                var row = new AdminUserViewModel
                {
                    User = user,
                    Role = role,
                    Suspended = await _users.IsLockedOutAsync(user)
                };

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
        public async Task<IActionResult> ChangeStatus(string id, bool suspend, [FromServices] AuditLogService audit, string? source = null)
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

            var before = new { user.LockoutEnabled, user.LockoutEnd };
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

            await audit.RecordOutcomeAsync(User, suspend ? "UserSuspended" : "UserReactivated", "User", id,
                result.Succeeded ? "Account status updated." : "Account status update did not complete; partial changes may exist.",
                before, result.Succeeded ? (object)new { user.LockoutEnabled, user.LockoutEnd } : new { RequestedSuspension = suspend }, result.Succeeded);

            if (!result.Succeeded)
            {
                TempData["UserError"] = "Could not update account status.";
            }

            return source == "agents" ? RedirectToAction("Agents", "Agents") : source == "technicians" ? RedirectToAction("Technicians", "Technicians") : RedirectToAction(nameof(Users), new { type = isCompanyAdmin ? "CompanyAdmin" : "Individual" });
        }
    }
}
