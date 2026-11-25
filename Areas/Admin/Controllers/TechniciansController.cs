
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
        public IActionResult TechnicianDetails() => View();

        [HttpGet("admin-technicians")]
        public async Task<IActionResult> Technicians()
        {
            var technicians = await _context.Technicians
                .Include(t => t.User)
                .Where(t => t.TechnicianType == "Independent")
                .OrderBy(t => t.TechnicianId)
                .ToListAsync();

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
