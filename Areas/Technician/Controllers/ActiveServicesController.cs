using HomeMindOrange1.Areas.Individual.Controllers;
using HomeMindOrange1.Services;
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
            var request = await _context.ServiceRequests.Include(r => r.StatusHistory).Include(r => r.Estimates).Include(r => r.Payment).Include(r => r.Invoice)
                .SingleOrDefaultAsync(r => r.ServiceRequestId == id && r.Technician != null && r.Technician.UserId == userId && r.Technician.IsApproved && !r.Technician.IsRejected);
            if (request == null) return NotFound();
            var estimate = await _context.ServiceEstimates.Where(e => e.ServiceRequestId == id)
                .OrderByDescending(e => e.ServiceEstimateId).FirstOrDefaultAsync();
            if (stage != "RepairStarted" || request.RequestStatus != "Assigned" || estimate?.Status != "Approved" ||
                request.StatusHistory.Any(h => h.Status == "RepairStarted"))
                return BadRequest("Repair can start only after approval of the latest estimate.");
            request.RequestStatus = "InProgress";
            _context.RequestStatusHistories.Add(new RequestStatusHistory { ServiceRequestId = id, Status = "RepairStarted", ChangedAt = DateTime.UtcNow });
            var company = await _context.Devices.Where(d => d.DeviceId == request.DeviceId).Select(d => d.CompanyId).SingleAsync();
            _context.Notifications.Add(new Notification { UserId = request.UserId, Title = "Repair started", Message = "Repair has started for HM-" + id + ".", TargetUrl = company.HasValue ? "/company-requests?requestId=" + id : "/services-history?details=" + id });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(ActiveServices));
        }

        [HttpGet("technician-active-services/tracking/{id:int}")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Tracking(int id)
        {
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var r = await _context.ServiceRequests.AsNoTracking()
                .Include(x => x.Estimates).Include(x => x.StatusHistory).Include(x => x.Invoice).Include(x => x.Payment)
                .SingleOrDefaultAsync(x => x.ServiceRequestId == id && x.Technician != null &&
                    x.Technician.UserId == uid && x.Technician.IsApproved && !x.Technician.IsRejected);
            return r == null ? NotFound() : Json(new { version = MaintenanceWorkflow.Version(r) });
        }

        [HttpGet("technician-active-services")]
        public async Task<IActionResult> ActiveServices(string? status = null, int pageNumber = 1)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var query = _context.ServiceRequests
                .Include(r => r.StatusHistory).Include(r => r.Estimates).Include(r => r.Payment).Include(r => r.Invoice)
                .Include(r => r.User)
                .Include(r => r.Device)
                .Where(r => r.Technician != null && r.Technician.UserId == userId &&
                    r.Technician.IsApproved && !r.Technician.IsRejected &&
                    (r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" ||
                     r.RequestStatus == "WaitingApproval" || r.RequestStatus == "AwaitingPayment"));
            ViewData["AssignedCount"] = await query.CountAsync(r => r.RequestStatus == "Assigned");
            ViewData["InProgressCount"] = await query.CountAsync(r => r.RequestStatus == "InProgress");
            ViewData["WaitingApprovalCount"] = await query.CountAsync(r => r.RequestStatus == "WaitingApproval");
            ViewData["AwaitingPaymentCount"] = await query.CountAsync(r => r.RequestStatus == "AwaitingPayment");
            ViewData["ActiveTotal"] = await query.CountAsync();
            if (status is "Assigned" or "InProgress" or "WaitingApproval" or "AwaitingPayment") query = query.Where(r => r.RequestStatus == status);
            var paged = await IndividualPaging.Apply(query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ServiceRequestId), ViewData, pageNumber);
            var requests = await paged.ToListAsync();
            return View(requests);
        }
    }
}
