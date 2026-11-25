using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Management.Controllers
{
    [Area("Management")]
    [Authorize(Roles = "Individual,CompanyAdmin,Admin")]
    public class WarrantyController : Controller
    {
        private readonly ApplicationDbContext _context;

        public WarrantyController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("management/warranty")]
        public async Task<IActionResult> Warranty()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Challenge();
            var query = _context.Devices.AsNoTracking().Include(d => d.Manufacturer).AsQueryable();
            if (User.IsInRole("Individual"))
                query = query.Where(d => d.UserId == userId && d.CompanyId == null);
            else if (User.IsInRole("CompanyAdmin"))
                query = query.Where(d => d.Company != null && d.Company.UserId == userId);
            var devices = await query.OrderBy(d => d.WarrantyEndDate == null).ThenBy(d => d.WarrantyEndDate).ToListAsync();
            return View("~/Areas/Management/Views/Warranty/Warranty.cshtml", devices);
        }
    }
}
