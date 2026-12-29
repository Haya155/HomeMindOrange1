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
    public class ServiceCompletionController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ServiceCompletionController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager)
            : base(context, signInManager)
        {
            _context = context;
        }

        private IQueryable<ServiceRequest> EligibleRequests()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _context.ServiceRequests.Where(r => r.Technician != null &&
                r.Technician.UserId == userId && r.Technician.IsApproved && !r.Technician.IsRejected &&
                r.RequestStatus == "InProgress" && r.StatusHistory.Any(h => h.Status == "RepairStarted") && r.Invoice == null);
        }

        [HttpGet("service-completion")]
        public async Task<IActionResult> ServiceCompletion(int id)
        {
            var request = await EligibleRequests().Include(r => r.Device).Include(r => r.User)
                .Include(r => r.Estimates).FirstOrDefaultAsync(r => r.ServiceRequestId == id);
            if (request == null) return NotFound();
            var estimate = request.Estimates.Where(e => e.Status == "Approved")
                .OrderByDescending(e => e.ServiceEstimateId).FirstOrDefault();
            if (estimate == null) return BadRequest("An approved estimate is required.");
            ViewBag.ApprovedAmount = estimate.EstimatedAmount;
            return View(request);
        }

        [HttpPost("service-completion")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ServiceCompletion(int id, string faultFound, string? partsReplaced,
            string workDescription, decimal invoiceTotal, string? invoiceNotes, bool qualityCheck, decimal? partsCost, decimal? laborCost)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var request = await EligibleRequests().AsNoTracking().Include(r => r.Estimates)
                .FirstOrDefaultAsync(r => r.ServiceRequestId == id);
            if (request == null) return NotFound();
            var estimate = request.Estimates.Where(e => e.Status == "Approved")
                .OrderByDescending(e => e.ServiceEstimateId).FirstOrDefault();
            if (estimate == null) return BadRequest("An approved estimate is required.");
            if (!ModelState.IsValid || !qualityCheck || string.IsNullOrWhiteSpace(faultFound) ||
                string.IsNullOrWhiteSpace(workDescription) || faultFound.Length > 1000 || workDescription.Length > 2000 ||
                (partsReplaced?.Length ?? 0) > 1000 || (invoiceNotes?.Length ?? 0) > 1000 ||
                !partsCost.HasValue || !laborCost.HasValue || partsCost < 0 || laborCost < 0 ||
                decimal.Round(partsCost.GetValueOrDefault(), 2) != partsCost || decimal.Round(laborCost.GetValueOrDefault(), 2) != laborCost ||
                invoiceTotal != partsCost.GetValueOrDefault() + laborCost.GetValueOrDefault() || invoiceTotal < 0 ||
                invoiceTotal > estimate.EstimatedAmount || decimal.Round(invoiceTotal, 2) != invoiceTotal)
            {
                TempData["Error"] = "Complete all required fields, confirm testing and enter an amount no higher than the approved estimate.";
                return RedirectToAction(nameof(ServiceCompletion), new { id });
            }
            var now = DateTime.UtcNow;
            var changed = await EligibleRequests().Where(r => r.ServiceRequestId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.RequestStatus, "AwaitingPayment")
                    .SetProperty(r => r.CompletedAt, (DateTime?)null));
            if (changed == 0) return Conflict();
            _context.ServiceInvoices.Add(new ServiceInvoice
            {
                ServiceRequestId = id,
                TotalAmount = invoiceTotal,
                Status = "PendingApproval",
                CreatedAt = now,
                Notes = $"Fault: {faultFound}\nParts replaced: {partsReplaced}\nWork completed: {workDescription}\nNotes: {invoiceNotes}",
                Items = new List<ServiceInvoiceItem> {
                    new ServiceInvoiceItem { Description = "Parts: " + (string.IsNullOrWhiteSpace(partsReplaced) ? "No parts replaced" : partsReplaced.Trim()), Quantity = 1, UnitPrice = partsCost!.Value },
                    new ServiceInvoiceItem { Description = "Labor / repair work", Quantity = 1, UnitPrice = laborCost!.Value }
                }
            });
            _context.RequestStatusHistories.Add(new RequestStatusHistory
            {
                ServiceRequestId = id,
                Status = "AwaitingPayment",
                ChangedAt = now,
                Notes = "Repair completed. Invoice awaiting customer approval."
            });
            var companyId = await _context.Devices.Where(d => d.DeviceId == request.DeviceId).Select(d => d.CompanyId).SingleAsync();
            _context.Notifications.Add(new Notification
            {
                UserId = request.UserId,
                Title = "Invoice ready",
                Message = "Your service invoice is ready for review.",
                TargetUrl = $"{(companyId.HasValue ? "/company-invoice-payment" : "/invoice-payment")}?id={id}"
            });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = "Invoice sent to the customer.";
            return RedirectToAction("ActiveServices", "ActiveServices", new { area = "Technician" });
        }
    }
}
