using HomeMindOrange1.Areas.Individual.Controllers;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers;

[Area("ServiceCenter")]
[Authorize(Roles = "ServiceCenter")]
public class StaffController : Controller
{
    private readonly ApplicationDbContext _context;
    public StaffController(ApplicationDbContext context) => _context = context;

    private async Task<int?> CenterId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _context.ServiceCenters.Where(c => c.UserId == userId)
            .Select(c => (int?)c.ServiceCenterId).FirstOrDefaultAsync();
    }

    [HttpGet("service-center-staff")]
    public async Task<IActionResult> Staff(string? search = null, string? availability = null, int pageNumber = 1)
    {
        var centerId = await CenterId();
        if (centerId == null) return NotFound();
        var query = _context.Technicians.Include(t => t.User)
            .Include(t => t.AssignedRequests)
            .Include(t => t.Categories).ThenInclude(tc => tc.Category)
            .Where(t => t.ServiceCenterId == centerId && t.TechnicianType == "Authorized");
        ViewBag.Categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search)) query = query.Where(t => (t.StaffName != null && t.StaffName.Contains(search)) || (t.User != null && t.User.FullName.Contains(search)) || (t.Specialization != null && t.Specialization.Contains(search)) || t.Categories.Any(c => c.Category.Name.Contains(search)));
        if (availability == "available") query = query.Where(t => t.IsAvailable);
        else if (availability == "unavailable") query = query.Where(t => !t.IsAvailable);
        var paged = await IndividualPaging.Apply(query.OrderBy(t => t.TechnicianId), ViewData, pageNumber);
        var staff = await paged.ToListAsync();
        return View(staff);
    }

    [HttpPost("service-center-staff/save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id, string name, string? phone, int[]? categoryIds, int years, bool available)
    {
        var centerId = await CenterId();
        if (centerId == null) return NotFound();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(name) || name.Length > 100 ||
            categoryIds == null || categoryIds.Length == 0 ||
            (phone?.Length ?? 0) > 30 || years < 0 || years > 70)
        {
            TempData["StaffError"] = "Please enter valid technician details.";
            return RedirectToAction(nameof(Staff));
        }
        var selectedIds = categoryIds.Distinct().ToList();
        var categories = await _context.Categories.Where(c => selectedIds.Contains(c.CategoryId)).ToListAsync();
        if (categories.Count != selectedIds.Count)
        {
            TempData["StaffError"] = "Please select valid specializations.";
            return RedirectToAction(nameof(Staff));
        }
        global::HomeMindOrange1.Models.Technician technician;
        if (id == 0)
        {
            technician = new global::HomeMindOrange1.Models.Technician { ServiceCenterId = centerId, TechnicianType = "Authorized", IsApproved = true };
            _context.Technicians.Add(technician);
        }
        else
        {
            var existing = await _context.Technicians.Include(t => t.Categories).FirstOrDefaultAsync(t => t.TechnicianId == id && t.ServiceCenterId == centerId && t.TechnicianType == "Authorized");
            if (existing == null) return NotFound();
            technician = existing;
        }
        technician.StaffName = name.Trim();
        technician.StaffPhone = phone?.Trim();
        technician.Specialization = null;
        foreach (var link in technician.Categories.Where(c => !selectedIds.Contains(c.CategoryId)).ToList())
            _context.TechnicianCategorys.Remove(link);
        foreach (var categoryId in selectedIds)
        {
            if (!technician.Categories.Any(c => c.CategoryId == categoryId))
                technician.Categories.Add(new TechnicianCategory { CategoryId = categoryId });
        }
        technician.YearsOfExperience = years;
        technician.IsAvailable = available;
        await _context.SaveChangesAsync();
        TempData["StaffSuccess"] = "Technician saved successfully.";
        return RedirectToAction(nameof(Staff));
    }
}
