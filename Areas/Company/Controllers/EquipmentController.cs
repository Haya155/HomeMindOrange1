using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers;

[Area("Company")]
[Authorize(Roles = "CompanyAdmin")]
public class EquipmentController : CompanyControllerBase
{
    private readonly ApplicationDbContext _db;
    public EquipmentController(ApplicationDbContext db) : base(db) { _db = db; }

    private Task<int?> GetCompanyId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return _db.Companies.Where(c => c.UserId == userId).Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
    }

    private async Task LoadLists(int companyId)
    {
        var locations = await _db.CompanyLocations.Where(l => l.CompanyId == companyId).OrderBy(l => l.Name).ToListAsync();
        ViewBag.HasLocations = locations.Count > 0;
        ViewBag.Locations = new SelectList(locations, "CompanyLocationId", "Name");
        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "CategoryId", "Name");
        ViewBag.Manufacturers = new SelectList(await _db.Manufacturers.OrderBy(m => m.Name).ToListAsync(), "ManufacturerId", "Name");
    }

    [HttpGet("company-add-equipment")]
    public async Task<IActionResult> AddEquipment(int? locationId)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        await LoadLists(companyId.Value);
        var locations = await _db.CompanyLocations.AsNoTracking()
            .Where(l => l.CompanyId == companyId.Value)
            .OrderBy(l => l.CompanyLocationId).ToListAsync();
        var selected = locations.FirstOrDefault(l => l.CompanyLocationId == locationId)
            ?? locations.FirstOrDefault(l => l.Name == "Main Branch")
            ?? locations.FirstOrDefault();
        return View(new CompanyEquipmentForm { CompanyLocationId = selected?.CompanyLocationId });
    }

    [HttpPost("company-add-equipment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddEquipment(CompanyEquipmentForm form)
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        var location = await _db.CompanyLocations.FirstOrDefaultAsync(l => l.CompanyLocationId == form.CompanyLocationId && l.CompanyId == companyId);
        if (form.CompanyLocationId.HasValue && location == null) ModelState.AddModelError(nameof(form.CompanyLocationId), "Choose a valid company location.");
        if (form.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.CategoryId == form.CategoryId)) ModelState.AddModelError(nameof(form.CategoryId), "Choose a valid category.");
        if (form.ManufacturerId.HasValue && !await _db.Manufacturers.AnyAsync(m => m.ManufacturerId == form.ManufacturerId)) ModelState.AddModelError(nameof(form.ManufacturerId), "Choose a valid manufacturer.");
        if (form.PurchaseDate.HasValue && form.PurchaseDate.Value.Date > HomeMindOrange1.Services.JordanTime.Today) ModelState.AddModelError(nameof(form.PurchaseDate), "Purchase date cannot be in the future.");
        if (form.PurchaseDate.HasValue && form.WarrantyEndDate.HasValue && form.WarrantyEndDate < form.PurchaseDate) ModelState.AddModelError(nameof(form.WarrantyEndDate), "Warranty end cannot be before purchase date.");
        if (!ModelState.IsValid || location == null)
        {
            await LoadLists(companyId.Value);
            return View(form);
        }
        _db.Devices.Add(new Device
        {
            Name = form.Name.Trim(),
            CompanyId = companyId.Value,
            CompanyLocationId = location.CompanyLocationId,
            Location = location.Name,
            CategoryId = form.CategoryId!.Value,
            ManufacturerId = form.ManufacturerId!.Value,
            ModelNumber = form.ModelNumber,
            SerialNumber = form.SerialNumber,
            PurchaseDate = form.PurchaseDate,
            WarrantyEndDate = form.WarrantyEndDate,
            PurchasePrice = form.PurchasePrice,
            MaintenanceInterval = form.MaintenanceInterval,
            Notes = form.Notes
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Device added successfully.";
        return RedirectToAction(nameof(Equipment));
    }

    [HttpGet("company-equipment")]
    public async Task<IActionResult> Equipment()
    {
        var companyId = await GetCompanyId();
        if (companyId == null) return Forbid();
        var devices = await _db.Devices.AsNoTracking().Where(d => d.CompanyId == companyId)
            .Include(d => d.Category).Include(d => d.Manufacturer).Include(d => d.CompanyLocation)
            .Include(d => d.ServiceRequests).OrderBy(d => d.Name).ToListAsync();
        return View(devices);
    }
}
