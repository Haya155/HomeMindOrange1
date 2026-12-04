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
    public class InvoicePaymentController : CompanyControllerBase
    {
        private readonly ApplicationDbContext _context;
        public InvoicePaymentController(ApplicationDbContext context) : base(context) => _context = context;

        private IQueryable<ServiceInvoice> MyInvoices()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _context.ServiceInvoices.Where(i => i.ServiceRequest.UserId == userId && i.ServiceRequest.Device.Company != null && i.ServiceRequest.Device.Company.UserId == userId &&
                i.ServiceRequest.RequestStatus == "Completed" && i.ServiceRequest.Technician != null &&
                i.ServiceRequest.Technician.TechnicianType == "Independent");
        }

        [HttpGet("company-invoice-payment")]
        public async Task<IActionResult> InvoicePayment(int id)
        {
            var invoice = await MyInvoices().AsNoTracking()
                .Include(i => i.ServiceRequest).ThenInclude(r => r.Device)
                .Include(i => i.ServiceRequest).ThenInclude(r => r.Technician).ThenInclude(t => t!.User)
                .Include(i => i.ServiceRequest).ThenInclude(r => r.Payment)
                .Include(i => i.ServiceRequest).ThenInclude(r => r.Estimates)
                .FirstOrDefaultAsync(i => i.ServiceRequestId == id);
            if (invoice == null) return NotFound();
            return View(invoice);
        }

        [HttpPost("company-invoice-payment")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InvoicePayment(int id, bool workConfirmed, string paymentMethod)
        {
            if (!workConfirmed || paymentMethod != "Cash")
            {
                TempData["Error"] = "Confirm the completed work and select an available payment method.";
                return RedirectToAction(nameof(InvoicePayment), new { id });
            }
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var invoice = await MyInvoices().AsNoTracking().FirstOrDefaultAsync(i => i.ServiceRequestId == id);
            if (invoice == null) return NotFound();
            var now = DateTime.UtcNow;
            var changed = await MyInvoices().Where(i => i.ServiceInvoiceId == invoice.ServiceInvoiceId &&
                i.Status == "PendingApproval" && i.ServiceRequest.Payment == null)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, "Approved")
                    .SetProperty(i => i.ApprovedAt, (DateTime?)now));
            if (changed == 0) return Conflict("Invoice already processed or unavailable.");
            _context.Payments.Add(new Payment
            {
                ServiceRequestId = id,
                Amount = invoice.TotalAmount,
                PaymentMethod = "Cash",
                PaymentStatus = "Pending",
                PaidAt = null
            });
            var technicianId = await _context.ServiceRequests.Where(r => r.ServiceRequestId == id).Select(r => r.TechnicianId).FirstOrDefaultAsync();
            var notificationUserId = await _context.Technicians.Where(t => t.TechnicianId == technicianId).Select(t => t.UserId).FirstOrDefaultAsync();
            if (!string.IsNullOrEmpty(notificationUserId))
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = notificationUserId,
                    Title = "Confirm cash payment",
                    Message = "Customer reported cash payment for HM-" + id + ". Confirm only after receiving it.",
                    TargetUrl = "/technician-earnings",
                    CreatedAt = DateTime.UtcNow
                });
            }
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(InvoicePayment), new { id });
        }
    }
}
