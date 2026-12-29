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
        public async Task<IActionResult> Technicians(string? search, string? provider, int pageNumber = 1)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Challenge();
            var companyId = await _db.Companies.Where(c => c.UserId == userId)
                .Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
            if (companyId == null) return Forbid();

            var completed = _db.ServiceRequests.AsNoTracking()
                .Where(r => r.Device.CompanyId == companyId && r.RequestStatus == "Completed" && r.TechnicianId != null);
            var matching = completed;
            if (provider is "Independent" or "Authorized") matching = matching.Where(r => r.Technician!.TechnicianType == provider);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                matching = matching.Where(r => (r.Technician!.User != null && r.Technician.User.FullName.Contains(term)) ||
                    (r.Technician.StaffName != null && r.Technician.StaffName.Contains(term)) ||
                    (r.Technician.Specialization != null && r.Technician.Specialization.Contains(term)) ||
                    (r.Technician.ServiceCenter != null && r.Technician.ServiceCenter.Name.Contains(term)) ||
                    r.Technician.Categories.Any(c => c.Category.Name.Contains(term)));
            }
            var ids = matching.Select(r => r.TechnicianId!.Value).Distinct().OrderBy(id => id);
            var paged = await CompanyPaging.Apply(ids, ViewData, pageNumber);
            var selected = await paged.ToListAsync();
            ViewBag.Search = search; ViewBag.Provider = provider;
            var requests = await completed.Where(r => selected.Contains(r.TechnicianId!.Value))
                .Include(r => r.Technician).ThenInclude(t => t!.User)
                .Include(r => r.Technician).ThenInclude(t => t!.ServiceCenter)
                .Include(r => r.Technician).ThenInclude(t => t!.Categories).ThenInclude(c => c.Category)
                .Include(r => r.Review)
                .OrderByDescending(r => r.CompletedAt ?? r.CreatedAt)
                .ToListAsync();
            // Match the eligibility rules used by LiveDispatch; a center, not its staff member,
            // receives a repeat request for authorized service.
            var now = DateTime.UtcNow;
            var centerIds = requests.Where(r => r.Technician != null && r.Technician.TechnicianType == "Authorized" && r.Technician.ServiceCenterId.HasValue)
                .Select(r => r.Technician!.ServiceCenterId!.Value).Distinct().ToList();
            ViewBag.RequestableTechnicians = (await _db.Technicians.AsNoTracking()
                .Where(t => selected.Contains(t.TechnicianId) && t.TechnicianType == "Independent" &&
                    t.IsAvailable && t.IsApproved && !t.IsRejected && t.User != null &&
                    (!t.User.LockoutEnabled || t.User.LockoutEnd == null || t.User.LockoutEnd <= now) &&
                    _db.ProviderSubscriptions.Any(s => s.TechnicianId == t.TechnicianId && s.IsActive && s.Plan.IsActive &&
                        (s.TrialEndDate >= now || (s.PaidUntil.HasValue && s.PaidUntil.Value >= now))))
                .Select(t => t.TechnicianId).ToListAsync()).ToHashSet();
            ViewBag.RequestableCenters = (await _db.ServiceCenters.AsNoTracking()
                .Where(c => centerIds.Contains(c.ServiceCenterId) && c.IsApproved && !c.IsRejected &&
                    (!c.User.LockoutEnabled || c.User.LockoutEnd == null || c.User.LockoutEnd <= now) &&
                    _db.ProviderSubscriptions.Any(s => s.ServiceCenterId == c.ServiceCenterId && s.IsActive && s.Plan.IsActive &&
                        (s.TrialEndDate >= now || (s.PaidUntil.HasValue && s.PaidUntil.Value >= now))))
                .Select(c => c.ServiceCenterId).ToListAsync()).ToHashSet();
            return View(requests);
        }
    }
}
