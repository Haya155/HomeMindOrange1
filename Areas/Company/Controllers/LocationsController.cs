using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class LocationsController : CompanyControllerBase
    {
        private readonly ApplicationDbContext _db;

        public LocationsController(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        private Task<int?> GetCompanyId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _db.Companies.Where(c => c.UserId == userId)
                .Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
        }

        [HttpGet("company-locations")]
        public async Task<IActionResult> Locations(int pageNumber = 1)
        {
            var companyId = await GetCompanyId();
            if (companyId == null) return Forbid();
            var query = _db.CompanyLocations.AsNoTracking().Where(l => l.CompanyId == companyId);
            ViewBag.TotalLocations = await query.CountAsync();
            ViewBag.TotalDevices = await _db.Devices.CountAsync(d => d.CompanyId == companyId && d.CompanyLocationId != null);
            var paged = await CompanyPaging.Apply(query.OrderBy(l => l.Name).ThenBy(l => l.CompanyLocationId), ViewData, pageNumber);
            var locations = await paged.Include(l => l.Devices).ToListAsync();
            return View(locations);
        }

        [HttpPost("company-locations/budget")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Budget(int id, decimal? amount)
        {
            var companyId = await GetCompanyId();
            if (companyId == null) return Forbid();
            var location = await _db.CompanyLocations.FirstOrDefaultAsync(l => l.CompanyId == companyId && l.CompanyLocationId == id);
            if (location == null) return NotFound();
            if (!ModelState.IsValid || amount is < 0 or > 100000000 || (amount.HasValue && decimal.Round(amount.Value, 2) != amount.Value)) return BadRequest("Invalid budget.");
            location.MonthlyMaintenanceBudget = amount;
            await _db.SaveChangesAsync();
            return RedirectToAction("Dashboard", "Dashboard", new { locationId = id });
        }

        private bool ValidBudget(decimal? amount)
        {
            return !amount.HasValue ||
                (amount.Value >= 0 &&
                 amount.Value <= 100000000 &&
                 decimal.Round(amount.Value, 2) == amount.Value);
        }
        private bool Valid(string? name, string? city, string? address)
        {
            return !string.IsNullOrWhiteSpace(name) && name.Length <= 150
                && !string.IsNullOrWhiteSpace(city) && city.Length <= 100
                && !string.IsNullOrWhiteSpace(address) && address.Length <= 250;
        }


        [HttpPost("company-locations/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(
            string? name,
            string? city,
            string? address,
            decimal? monthlyMaintenanceBudget)
        {
            var companyId = await GetCompanyId();
            if (companyId == null) return Forbid();

            if (!ModelState.IsValid ||
                !Valid(name, city, address) ||
                !ValidBudget(monthlyMaintenanceBudget))
            {
                TempData["LocationMessage"] =
                    "Please enter valid location details and budget.";

                return RedirectToAction(nameof(Locations));
            }

            _db.CompanyLocations.Add(new CompanyLocation
            {
                CompanyId = companyId.Value,
                Name = name!.Trim(),
                City = city!.Trim(),
                Address = address!.Trim(),
                MonthlyMaintenanceBudget = monthlyMaintenanceBudget
            });

            await _db.SaveChangesAsync();

            TempData["LocationMessage"] =
                "Location added successfully.";

            return RedirectToAction(nameof(Locations));
        }



        [HttpPost("company-locations/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            string? name,
            string? city,
            string? address,
            decimal? monthlyMaintenanceBudget)
        {
            var companyId = await GetCompanyId();
            if (companyId == null) return Forbid();

            var location = await _db.CompanyLocations
                .FirstOrDefaultAsync(l =>
                    l.CompanyLocationId == id &&
                    l.CompanyId == companyId);

            if (location == null) return NotFound();

            if (!ModelState.IsValid ||
                !Valid(name, city, address) ||
                !ValidBudget(monthlyMaintenanceBudget))
            {
                TempData["LocationMessage"] =
                    "Please enter valid location details and budget.";

                return RedirectToAction(nameof(Locations));
            }

            location.Name = name!.Trim();
            location.City = city!.Trim();
            location.Address = address!.Trim();
            location.MonthlyMaintenanceBudget = monthlyMaintenanceBudget;

            await _db.SaveChangesAsync();

            TempData["LocationMessage"] =
                "Location updated successfully.";

            return RedirectToAction(nameof(Locations));
        }


        [HttpPost("company-locations/delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var companyId = await GetCompanyId();
            if (companyId == null) return Forbid();
            var location = await _db.CompanyLocations.FirstOrDefaultAsync(l => l.CompanyLocationId == id && l.CompanyId == companyId);
            if (location == null) return NotFound();
            await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT CompanyLocationId FROM dbo.CompanyLocations WITH (UPDLOCK, HOLDLOCK) WHERE CompanyLocationId = {id}");
            await _db.Entry(location).ReloadAsync();
            if (_db.Entry(location).State == EntityState.Detached || location.CompanyId != companyId) return NotFound();
            if (await _db.Devices.AnyAsync(d => d.CompanyLocationId == id))
            {
                TempData["LocationMessage"] = "This location has devices and cannot be deleted.";
                return RedirectToAction(nameof(Locations));
            }
            if (await _db.CompanyLocations.CountAsync(l => l.CompanyId == companyId) <= 1)
            {
                TempData["LocationMessage"] = "Keep at least one company location. You can edit its details.";
                return RedirectToAction(nameof(Locations));
            }
            _db.CompanyLocations.Remove(location);
            try
            {
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["LocationMessage"] = "Location deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["LocationMessage"] = "Location could not be deleted because it may have related records.";
            }
            return RedirectToAction(nameof(Locations));
        }
    }
}
