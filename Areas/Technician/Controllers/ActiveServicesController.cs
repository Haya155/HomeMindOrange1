using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Technician.Controllers
{
    [Area("Technician")]
    [Authorize(Roles = "Technician")]
    public class ActiveServicesController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ActiveServicesController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager)
            : base(context, signInManager)
        {
            _context = context;
        }

        [HttpPost("technician-active-services/visit"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Visit(int id, string stage)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var request = await _context.ServiceRequests.Include(r => r.StatusHistory)
                .SingleOrDefaultAsync(r => r.ServiceRequestId == id && r.Technician != null && r.Technician.UserId == userId && r.Technician.IsApproved && !r.Technician.IsRejected);
            if (request == null) return NotFound();
            if (request.RequestStatus != "Assigned" && request.RequestStatus != "WaitingApproval" && request.RequestStatus != "InProgress") return BadRequest();
            var history = request.StatusHistory;
            var expected = !history.Any(h => h.Status == "OnTheWay") ? "OnTheWay" : !history.Any(h => h.Status == "Arrived") ? "Arrived" : "RepairStarted";
            if (stage != expected || history.Any(h => h.Status == stage) || (stage == "RepairStarted" && request.RequestStatus != "InProgress")) return BadRequest();
            _context.RequestStatusHistories.Add(new RequestStatusHistory { ServiceRequestId = id, Status = stage, ChangedAt = DateTime.UtcNow });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(ActiveServices));
        }

        [HttpGet("technician-active-services")]
        public async Task<IActionResult> ActiveServices()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var requests = await _context.ServiceRequests
                .Include(r => r.StatusHistory)
                .Include(r => r.User)
                .Include(r => r.Device)
                .Where(r => r.Technician != null && r.Technician.UserId == userId &&
                    r.Technician.IsApproved && !r.Technician.IsRejected &&
                    (r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" ||
                     r.RequestStatus == "WaitingApproval"))
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            return View(requests);
        }
    }
}
