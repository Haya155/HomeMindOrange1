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
        public async Task<IActionResult> Locations()
        {
            var companyId = await GetCompanyId();
            if (companyId == null) return Forbid();
            var locations = await _db.CompanyLocations.AsNoTracking()
                .Where(l => l.CompanyId == companyId)
                .Include(l => l.Devices).OrderBy(l => l.Name).ToListAsync();
            return View(locations);
        }

        private bool Valid(string? name, string? city, string? address)
        {
            return !string.IsNullOrWhiteSpace(name) && name.Length <= 150
                && !string.IsNullOrWhiteSpace(city) && city.Length <= 100
                && !string.IsNullOrWhiteSpace(address) && address.Length <= 250;
        }

        [HttpPost("company-locations/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(string? name, string? city, string? address)
        {
            var companyId = await GetCompanyId();
            if (companyId == null) return Forbid();
            if (!Valid(name, city, address))
            {
                TempData["LocationMessage"] = "Please enter valid location details.";
                return RedirectToAction(nameof(Locations));
            }
            _db.CompanyLocations.Add(new CompanyLocation
            {
                CompanyId = companyId.Value,
                Name = name!.Trim(),
                City = city!.Trim(),
                Address = address!.Trim()
            });
            await _db.SaveChangesAsync();
            TempData["LocationMessage"] = "Location added successfully.";
            return RedirectToAction(nameof(Locations));
        }

        [HttpPost("company-locations/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string? name, string? city, string? address)
        {
            var companyId = await GetCompanyId();
            if (companyId == null) return Forbid();
            var location = await _db.CompanyLocations.FirstOrDefaultAsync(l => l.CompanyLocationId == id && l.CompanyId == companyId);
            if (location == null) return NotFound();
            if (!Valid(name, city, address))
            {
                TempData["LocationMessage"] = "Please enter valid location details.";
                return RedirectToAction(nameof(Locations));
            }
            location.Name = name!.Trim();
            location.City = city!.Trim();
            location.Address = address!.Trim();
            await _db.SaveChangesAsync();
            TempData["LocationMessage"] = "Location updated successfully.";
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
