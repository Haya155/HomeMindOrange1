using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class EstimateApprovalController : CompanyControllerBase
    {
        private readonly ApplicationDbContext _context;
        public EstimateApprovalController(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        private IQueryable<ServiceEstimate> PendingEstimates()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _context.ServiceEstimates.Where(e => e.ServiceRequest.UserId == userId && e.ServiceRequest.Device.Company != null && e.ServiceRequest.Device.Company.UserId == userId &&
                e.ServiceRequest.RequestStatus == "WaitingApproval" && e.Status == "Pending");
        }

        [HttpGet("company-estimate-approval")]
        public async Task<IActionResult> EstimateApproval(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var estimate = await _context.ServiceEstimates.Where(e => e.ServiceRequest.UserId == userId && e.ServiceRequest.Device.Company != null && e.ServiceRequest.Device.Company.UserId == userId)
                .Include(e => e.ServiceRequest).ThenInclude(r => r.Device)
                .Include(e => e.ServiceRequest).ThenInclude(r => r.StatusHistory)
                .Include(e => e.ServiceRequest).ThenInclude(r => r.Invoice)
                .Include(e => e.ServiceRequest).ThenInclude(r => r.Payment)
                .Include(e => e.Technician).ThenInclude(t => t!.User)
                .Where(e => e.ServiceRequestId == id)
                .OrderByDescending(e => e.ServiceEstimateId).FirstOrDefaultAsync();
            if (estimate == null) return NotFound();
            return View(estimate);
        }

        [HttpPost("company-estimate-approval")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EstimateApproval(int id, string decision, string? reason)
        {
            if (decision != "Approve" && decision != "Reject") return BadRequest();
            if (decision == "Reject" && (string.IsNullOrWhiteSpace(reason) || reason.Length > 200))
            {
                TempData["Error"] = "Please select a rejection reason.";
                return RedirectToAction(nameof(EstimateApproval), new { id });
            }
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var estimate = await PendingEstimates().AsNoTracking()
                .Where(e => e.ServiceRequestId == id)
                .OrderByDescending(e => e.ServiceEstimateId).FirstOrDefaultAsync();
            if (estimate == null) return NotFound();
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var status = "Assigned";
            var changed = await _context.ServiceRequests.Where(r => r.ServiceRequestId == id &&
                r.UserId == userId && r.Device.Company != null && r.Device.Company.UserId == userId && r.RequestStatus == "WaitingApproval")
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.RequestStatus, status));
            if (changed == 0) return Conflict();
            var estimateStatus = decision == "Approve" ? "Approved" : "Rejected";
            var now = DateTime.UtcNow;
            var updated = await _context.ServiceEstimates.Where(e => e.ServiceEstimateId == estimate.ServiceEstimateId && e.Status == "Pending")
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.Status, estimateStatus).SetProperty(e => e.RespondedAt, (DateTime?)now));
            if (updated == 0) return Conflict();
            _context.RequestStatusHistories.Add(new RequestStatusHistory
            {
                ServiceRequestId = id,
                Status = decision == "Approve" ? "EstimateApproved" : "EstimateRejected",
                ChangedAt = now,
                Notes = decision == "Approve" ? "Customer approved the estimate." : "Customer rejected the estimate: " + reason
            });
            var notificationUserId = await _context.Technicians.Where(t => t.TechnicianId == estimate.TechnicianId).Select(t => t.UserId).FirstOrDefaultAsync();
            if (!string.IsNullOrEmpty(notificationUserId))
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = notificationUserId,
                    Title = decision == "Approve" ? "Estimate approved" : "Estimate rejected",
                    Message = decision == "Approve" ? "Customer approved estimate HM-" + id + "." : "Customer rejected estimate HM-" + id + ": " + reason,
                    TargetUrl = "/technician-active-services",
                    CreatedAt = DateTime.UtcNow
                });
            }
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction("Requests", "Requests", new { area = "Company" });
        }
    }
}
