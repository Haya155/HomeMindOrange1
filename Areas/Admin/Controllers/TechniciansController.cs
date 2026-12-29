using HomeMindOrange1.Areas.Admin.Infrastructure;

using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class TechniciansController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TechniciansController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("admin-technician-details")]
        public IActionResult TechnicianDetails()
        {
            return RedirectToAction(nameof(Technicians));
        }

        [HttpGet("admin-technicians")]
        public async Task<IActionResult> Technicians(string? search, string? status, int pageNumber = 1)
        {
            var query = _context.Technicians.AsNoTracking().Where(t => t.TechnicianType == "Independent");
            ViewBag.PendingCount = await query.CountAsync(t => !t.IsApproved && !t.IsRejected);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToUpper();
                query = query.Where(t => (t.User != null && (t.User.FullName.ToUpper().Contains(term) || (t.User.Email ?? "").ToUpper().Contains(term))) || (t.StaffName ?? "").ToUpper().Contains(term));
            }
            if (status == "Pending") query = query.Where(t => !t.IsApproved && !t.IsRejected);
            else if (status == "Approved") query = query.Where(t => t.IsApproved);
            else if (status == "Rejected") query = query.Where(t => t.IsRejected);
            var paged = await this.PageAsync(query.OrderBy(t => t.TechnicianId), pageNumber);
            var technicians = await paged.Include(t => t.User).Include(t => t.Categories).ThenInclude(c => c.Category).ToListAsync();
            var ids = technicians.Select(t => t.TechnicianId).ToArray();
            var subscriptions = await _context.ProviderSubscriptions
                .Include(s => s.Plan)
                .Where(s => s.TechnicianId != null && ids.Contains(s.TechnicianId.Value))
                .OrderByDescending(s => s.StartDate)
                .ToListAsync();
            ViewBag.Subscriptions = subscriptions;
            ViewBag.Search = search;
            ViewBag.Status = status;
            return View(technicians);
        }

        [HttpPost("/Admin/ApproveTechnician")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveTechnician(int id, [FromServices] AuditLogService audit)
        {
            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t =>
                    t.TechnicianId == id &&
                    t.TechnicianType == "Independent");

            if (technician == null)
                return NotFound();

            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT TechnicianId FROM dbo.Technicians WITH (UPDLOCK, HOLDLOCK) WHERE TechnicianId = {id}");
            await _context.Entry(technician).ReloadAsync();
            if (!await _context.ProviderSubscriptions.AnyAsync(s => s.TechnicianId == id))
            {
                var plan = await _context.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == "Technician" && p.IsActive);
                if (plan == null) return BadRequest("No active technician plan.");
                var now = DateTime.UtcNow;
                _context.ProviderSubscriptions.Add(new ProviderSubscription { TechnicianId = id, ProviderPlanId = plan.ProviderPlanId, StartDate = now, TrialEndDate = now.AddDays(plan.TrialDays), IsActive = true });
            }
            var before = new { technician.IsApproved, technician.IsRejected };
            technician.IsApproved = true;
            technician.IsRejected = false;
            audit.Stage(User, "TechnicianApproved", "Technician", id, "Technician approval saved.", before, new { technician.IsApproved, technician.IsRejected });

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
            TempData["Success"] = "Technician approved successfully.";

            return RedirectToAction(nameof(Technicians));
        }

        [HttpPost("/Admin/RejectTechnician")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectTechnician(int id, [FromServices] AuditLogService audit)
        {
            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t =>
                    t.TechnicianId == id &&
                    t.TechnicianType == "Independent");

            if (technician == null)
                return NotFound();

            var before = new { technician.IsApproved, technician.IsRejected };
            technician.IsApproved = false;
            technician.IsRejected = true;
            audit.Stage(User, "TechnicianRejected", "Technician", id, "Technician rejection saved.", before, new { technician.IsApproved, technician.IsRejected });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Technician rejected successfully.";

            return RedirectToAction(nameof(Technicians));
        }
    }
}
