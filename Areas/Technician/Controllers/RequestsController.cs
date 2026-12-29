using HomeMindOrange1.Areas.Individual.Controllers;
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
    public class RequestsController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;

        public RequestsController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager)
            : base(context, signInManager)
        {
            _context = context;
        }

        private IQueryable<ServiceRequest> MyPendingRequests()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _context.ServiceRequests.Where(r => r.Technician != null &&
                r.Technician.UserId == userId && r.Technician.IsApproved &&
                !r.Technician.IsRejected && r.RequestStatus == "Pending");
        }

        [HttpGet("technician-requests")]
        public async Task<IActionResult> Requests(int pageNumber = 1)
        {
            var query = MyPendingRequests()
                .Include(r => r.User).Include(r => r.Device);
            var paged = await IndividualPaging.Apply(query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ServiceRequestId), ViewData, pageNumber);
            var requests = await paged.ToListAsync();
            return View(requests);
        }

        [HttpPost("technician-requests/accept")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            return await ChangeStatus(id, "Assigned", "Technician accepted the request.");
        }

        [HttpPost("technician-requests/decline")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(int id, string reason)
        {
            var reasons = new[] { "Too far from my area", "Not my specialty", "I am not available", "Other" };
            if (!reasons.Contains(reason)) return BadRequest();
            return await ChangeStatus(id, "Rejected", "Technician declined: " + reason);
        }

        private async Task<IActionResult> ChangeStatus(int id, string status, string notes)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var changed = await MyPendingRequests().Where(r => r.ServiceRequestId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.RequestStatus, status));
            if (changed == 0) return NotFound();

            _context.RequestStatusHistories.Add(new RequestStatusHistory
            {
                ServiceRequestId = id,
                Status = status,
                Notes = notes,
                ChangedAt = DateTime.UtcNow
            });
            if (status == "Rejected" || status == "Assigned")
            {
                var owner = await _context.ServiceRequests.Where(r => r.ServiceRequestId == id)
                    .Select(r => new { r.UserId, r.DeviceId, r.Device.CompanyId }).SingleAsync();
                _context.Notifications.Add(new Notification
                {
                    UserId = owner.UserId,
                    Title = status == "Assigned" ? "Request accepted" : "Request declined",
                    Message = status == "Assigned" ? "The technician accepted your service request." : "Choose another technician for your device.",
                    TargetUrl = status == "Assigned" ? (owner.CompanyId.HasValue ? "/company-requests" : "/live-dispatch") : $"{(owner.CompanyId.HasValue ? "/company-live-dispatch" : "/live-dispatch")}?deviceId={owner.DeviceId}"
                });
            }
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = status == "Assigned" ? "Request accepted." : "Request declined.";
            return RedirectToAction(nameof(Requests));
        }
    }
}
