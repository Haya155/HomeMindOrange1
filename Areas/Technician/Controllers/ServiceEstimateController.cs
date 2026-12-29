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
    public class ServiceEstimateController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ServiceEstimateController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager)
            : base(context, signInManager)
        {
            _context = context;
        }

        private IQueryable<ServiceRequest> MyRequests()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _context.ServiceRequests.Where(r => r.Technician != null &&
                r.Technician.UserId == userId && r.Technician.IsApproved &&
                !r.Technician.IsRejected && r.RequestStatus == "Assigned" && !r.Estimates.Any(e => e.Status == "Approved"));
        }

        [HttpGet("service-estimate")]
        public async Task<IActionResult> ServiceEstimate(int id)
        {
            var request = await MyRequests().Include(r => r.Device).Include(r => r.User)
                .FirstOrDefaultAsync(r => r.ServiceRequestId == id);
            if (request == null) return NotFound();
            return View(request);
        }

        [HttpPost("service-estimate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ServiceEstimate(int id, string diagnosis, string work, decimal parts, decimal labor)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(diagnosis) ||
                string.IsNullOrWhiteSpace(work) || diagnosis.Length > 1000 || work.Length > 2000 ||
                parts < 0 || labor < 0 || parts > 999999 || labor > 999999 ||
                decimal.Round(parts, 2) != parts || decimal.Round(labor, 2) != labor)
            {
                TempData["Error"] = "Please enter valid estimate details and costs.";
                return RedirectToAction(nameof(ServiceEstimate), new { id });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var request = await MyRequests().AsNoTracking().FirstOrDefaultAsync(r => r.ServiceRequestId == id);
            if (request == null) return NotFound();

            var changed = await MyRequests().Where(r => r.ServiceRequestId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.RequestStatus, "WaitingApproval"));
            if (changed == 0) return NotFound();

            _context.ServiceEstimates.Add(new ServiceEstimate
            {
                ServiceRequestId = id,
                TechnicianId = request.TechnicianId,
                PartsCost = parts,
                LaborCost = labor,
                EstimatedAmount = parts + labor,
                WorkDescription = "Diagnosis: " + diagnosis.Trim() + "\nWork: " + work.Trim(),
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            });

            _context.RequestStatusHistories.Add(new RequestStatusHistory
            {
                ServiceRequestId = id,
                Status = "WaitingApproval",
                Notes = "Technician sent a service estimate.",
                ChangedAt = DateTime.UtcNow
            });
            _context.Notifications.Add(new Notification
            {
                UserId = request.UserId,
                Title = "New service estimate",
                Message = "Review the estimate for HM-" + id + ".",
                TargetUrl = (await _context.Devices.AnyAsync(d => d.DeviceId == request.DeviceId && d.CompanyId != null)
                    ? "/company-estimate-approval" : "/estimate-approval") + "?id=" + id
            });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = "Estimate sent successfully.";
            return RedirectToAction("ActiveServices", "ActiveServices", new { area = "Technician" });
        }
    }
}
