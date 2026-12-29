using HomeMindOrange1.Areas.Individual.Controllers;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers
{
    [Area("ServiceCenter")]
    [Authorize(Roles = "ServiceCenter")]
    public class RequestsController : Controller
    {
        private readonly ApplicationDbContext _context;
        public RequestsController(ApplicationDbContext context) => _context = context;

        private async Task<int?> CenterId() => await _context.ServiceCenters
            .Where(c => c.UserId == User.FindFirstValue(ClaimTypes.NameIdentifier))
            .Select(c => (int?)c.ServiceCenterId).FirstOrDefaultAsync();

        [HttpGet("service-center-requests")]
        public async Task<IActionResult> Requests(string? status = null, int pageNumber = 1)
        {
            var id = await CenterId();
            if (id == null) return NotFound();
            ViewBag.Staff = await _context.Technicians.Include(t => t.Categories)
                .Where(t => t.ServiceCenterId == id && t.TechnicianType == "Authorized" && t.IsAvailable && t.IsApproved && !t.IsRejected).ToListAsync();
            var query = _context.ServiceRequests.Include(r => r.Device).ThenInclude(d => d.Category)
                .Include(r => r.User).Include(r => r.Technician).Include(r => r.WarrantyClaim)
                .Where(r => r.ServiceCenterId == id && r.WarrantyStatus == "UnderWarranty" && r.RequestStatus != "Completed" && r.RequestStatus != "Cancelled" && r.RequestStatus != "Rejected" && r.RequestStatus != "Escalated");
            if (status is "Assigned" or "InProgress" or "WaitingApproval" or "Pending") query = query.Where(r => r.RequestStatus == status);
            var paged = await IndividualPaging.Apply(query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ServiceRequestId), ViewData, pageNumber);
            var requests = await paged.ToListAsync();
            return View(requests);
        }

        [HttpPost("service-center-requests/assign")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(int requestId, int technicianId, bool verified)
        {
            var id = await CenterId();
            if (id == null) return NotFound();
            var r = await _context.ServiceRequests.Include(x => x.Device).Include(x => x.WarrantyClaim).Include(x => x.Device)
                .FirstOrDefaultAsync(x => x.ServiceRequestId == requestId && x.ServiceCenterId == id);
            if (r == null) return NotFound();
            var valid = verified && r.RequestStatus == "Pending" && r.WarrantyStatus == "UnderWarranty" &&
                await _context.ServiceCenterBrands.AnyAsync(b => b.ServiceCenterId == id && b.ManufacturerId == r.Device.ManufacturerId) &&
                await _context.Technicians.AnyAsync(t => t.TechnicianId == technicianId && t.ServiceCenterId == id && t.TechnicianType == "Authorized" && t.IsAvailable && t.IsApproved && !t.IsRejected && t.Categories.Any(c => c.CategoryId == r.Device.CategoryId));
            if (!valid) { TempData["Error"] = "Verify coverage and select an available technician with the matching specialization."; return RedirectToAction(nameof(Requests)); }
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var changed = await _context.ServiceRequests.Where(x => x.ServiceRequestId == requestId && x.ServiceCenterId == id && x.RequestStatus == "Pending")
                .ExecuteUpdateAsync(x => x.SetProperty(y => y.RequestStatus, "Assigned"));
            if (changed == 0) return Conflict();
            r.TechnicianId = technicianId;
            r.RequestStatus = "Assigned";
            if (r.WarrantyClaim == null) r.WarrantyClaim = new WarrantyClaim { ServiceRequestId = r.ServiceRequestId };
            r.WarrantyClaim.Status = "Approved";
            r.WarrantyClaim.Decision = "Covered";
            r.WarrantyClaim.DecidedAt = DateTime.UtcNow;
            _context.RequestStatusHistories.Add(new RequestStatusHistory { ServiceRequestId = requestId, Status = "Assigned", Notes = "Warranty coverage verified and technician assigned." });
            _context.Notifications.Add(new Notification { UserId = r.UserId, Title = "Warranty request accepted", Message = "Your service center has assigned a technician.", TargetUrl = r.Device.CompanyId.HasValue ? "/company-requests" : "/services-history" });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = "Technician assigned successfully.";
            return RedirectToAction(nameof(Requests));
        }
        [HttpPost("service-center-requests/reject")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int requestId, string reason)
        {
            var id = await CenterId();
            if (id == null) return NotFound();
            var r = await _context.ServiceRequests.Include(x => x.WarrantyClaim).Include(x => x.Device)
                .FirstOrDefaultAsync(x => x.ServiceRequestId == requestId && x.ServiceCenterId == id && x.RequestStatus == "Pending" && x.WarrantyStatus == "UnderWarranty");
            if (r == null) return NotFound();
            if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            { TempData["Error"] = "Enter a rejection reason (up to 500 characters)."; return RedirectToAction(nameof(Requests)); }
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var changed = await _context.ServiceRequests.Where(x => x.ServiceRequestId == requestId && x.ServiceCenterId == id && x.RequestStatus == "Pending")
                .ExecuteUpdateAsync(x => x.SetProperty(y => y.RequestStatus, "Escalated"));
            if (changed == 0) return Conflict();
            r.WarrantyClaim ??= new WarrantyClaim { ServiceRequestId = requestId };
            r.WarrantyClaim.Status = "Rejected";
            r.WarrantyClaim.Decision = "NotCovered";
            r.WarrantyClaim.DecisionNotes = reason.Trim();
            r.WarrantyClaim.DecidedAt = DateTime.UtcNow;
            r.RequestStatus = "Escalated";
            _context.RequestStatusHistories.Add(new RequestStatusHistory { ServiceRequestId = requestId, Status = "Escalated", Notes = reason.Trim() });
            _context.Notifications.Add(new Notification { UserId = r.UserId, Title = "Warranty coverage rejected", Message = reason.Trim(), TargetUrl = $"{(r.Device.CompanyId.HasValue ? "/company-live-dispatch" : "/live-dispatch")}?deviceId={r.DeviceId}&rejectedRequestId={requestId}" });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = "Warranty decision sent to customer.";
            return RedirectToAction(nameof(Requests));
        }
    }
}
