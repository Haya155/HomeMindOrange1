using HomeMindOrange1.Data;
using HomeMindOrange1.Areas.Individual.Controllers;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Management.Controllers
{
    [Area("Management")]
    [Authorize(Roles = "Individual,CompanyAdmin")]
    public class WarrantyController : Controller
    {
        private readonly ApplicationDbContext _context;

        public WarrantyController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("management/warranty")]
        public async Task<IActionResult> Warranty(string? status, int pageNumber = 1)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Challenge();
            var query = _context.Devices.AsNoTracking().Include(d => d.Manufacturer).AsQueryable();
            if (User.IsInRole("Individual"))
                query = query.Where(d => d.UserId == userId && d.CompanyId == null);
            else if (User.IsInRole("CompanyAdmin"))
                query = query.Where(d => d.Company != null && d.Company.UserId == userId);
            var today = JordanTime.Today;
            var soon = today.AddDays(30);
            ViewBag.Total = await query.CountAsync();
            ViewBag.Active = await query.CountAsync(d => d.WarrantyEndDate > soon);
            ViewBag.Soon = await query.CountAsync(d => d.WarrantyEndDate >= today && d.WarrantyEndDate <= soon);
            ViewBag.Expired = await query.CountAsync(d => d.WarrantyEndDate < today);
            ViewBag.Unknown = await query.CountAsync(d => d.WarrantyEndDate == null);
            if (status == "active") query = query.Where(d => d.WarrantyEndDate > soon);
            if (status == "soon") query = query.Where(d => d.WarrantyEndDate >= today && d.WarrantyEndDate <= soon);
            if (status == "expired") query = query.Where(d => d.WarrantyEndDate < today);
            if (status == "unknown") query = query.Where(d => d.WarrantyEndDate == null);
            ViewBag.Status = status;
            var paged = await IndividualPaging.Apply(query.OrderBy(d => d.WarrantyEndDate == null).ThenBy(d => d.WarrantyEndDate).ThenBy(d => d.DeviceId), ViewData, pageNumber);
            var devices = await paged.ToListAsync();
            return View("~/Areas/Management/Views/Warranty/Warranty.cshtml", devices);
        }
    }
}
