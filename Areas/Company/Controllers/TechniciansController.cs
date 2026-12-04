using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class TechniciansController : CompanyControllerBase
    {
        private readonly ApplicationDbContext _db;

        public TechniciansController(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        [HttpGet("company-technicians")]
        public async Task<IActionResult> Technicians()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Challenge();
            var companyId = await _db.Companies.Where(c => c.UserId == userId)
                .Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
            if (companyId == null) return Forbid();

            var requests = await _db.ServiceRequests.AsNoTracking()
                .Where(r => r.Device.CompanyId == companyId && r.RequestStatus == "Completed" && r.TechnicianId != null)
                .Include(r => r.Technician).ThenInclude(t => t!.User)
                .Include(r => r.Technician).ThenInclude(t => t!.ServiceCenter)
                .Include(r => r.Technician).ThenInclude(t => t!.Categories).ThenInclude(c => c.Category)
                .Include(r => r.Review)
                .OrderByDescending(r => r.CompletedAt ?? r.CreatedAt)
                .ToListAsync();
            return View(requests);
        }
    }
}
