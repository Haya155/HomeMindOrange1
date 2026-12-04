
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
        public async Task<IActionResult> Technicians(string? search, string? status)
        {
            var technicians = await _context.Technicians
                .Include(t => t.User)
                .Include(t => t.Categories).ThenInclude(c => c.Category)
                .Where(t => t.TechnicianType == "Independent")
                .OrderBy(t => t.TechnicianId)
                .ToListAsync();

            ViewBag.PendingCount = technicians.Count(t => !t.IsApproved && !t.IsRejected);
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                technicians = technicians.Where(t =>
                    (t.User?.FullName ?? t.StaffName ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (t.User?.Email ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            if (status == "Pending")
                technicians = technicians.Where(t => !t.IsApproved && !t.IsRejected).ToList();
            else if (status == "Approved")
                technicians = technicians.Where(t => t.IsApproved).ToList();
            else if (status == "Rejected")
                technicians = technicians.Where(t => t.IsRejected).ToList();

            var subscriptions = await _context.ProviderSubscriptions
                .Include(s => s.Plan)
                .Where(s => s.TechnicianId != null)
                .OrderByDescending(s => s.StartDate)
                .ToListAsync();
            ViewBag.Subscriptions = subscriptions;
            ViewBag.Search = search;
            ViewBag.Status = status;
            return View(technicians);
        }

        [HttpPost("/Admin/ApproveTechnician")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveTechnician(int id)
        {
            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t =>
                    t.TechnicianId == id &&
                    t.TechnicianType == "Independent");

            if (technician == null)
                return NotFound();

            technician.IsApproved = true;
            technician.IsRejected = false;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Technician approved successfully.";

            return RedirectToAction(nameof(Technicians));
        }

        [HttpPost("/Admin/RejectTechnician")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectTechnician(int id)
        {
            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t =>
                    t.TechnicianId == id &&
                    t.TechnicianType == "Independent");

            if (technician == null)
                return NotFound();

            technician.IsApproved = false;
            technician.IsRejected = true;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Technician rejected successfully.";

            return RedirectToAction(nameof(Technicians));
        }
    }
}
