using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.Individual.Controllers
{
    [Area("Individual")]
    [Authorize(Roles = "Individual")]
    public class InvoicePaymentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PayPalService _paypal;
        public InvoicePaymentController(ApplicationDbContext context, PayPalService paypal) { _context = context; _paypal = paypal; }

        private IQueryable<ServiceInvoice> MyInvoices()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _context.ServiceInvoices.Where(i => i.ServiceRequest.UserId == userId &&
                i.ServiceRequest.RequestStatus == "Completed" && i.ServiceRequest.Technician != null &&
                i.ServiceRequest.Technician.TechnicianType == "Independent");
        }

        [HttpGet("invoice-payment")]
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

        [HttpPost("invoice-payment")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InvoicePayment(int id, bool workConfirmed, string paymentMethod)
        {
            if (!workConfirmed || (paymentMethod != "Cash" && paymentMethod != "PayPal"))
            {
                TempData["Error"] = "Confirm the completed work and select an available payment method.";
                return RedirectToAction(nameof(InvoicePayment), new { id });
            }
            var invoice = await MyInvoices().AsNoTracking().FirstOrDefaultAsync(i => i.ServiceRequestId == id);
            if (invoice == null) return NotFound();
            if (paymentMethod == "PayPal")
            {
                if (!_paypal.IsConfigured)
                {
                    TempData["Error"] = "PayPal is not configured yet.";
                    return RedirectToAction(nameof(InvoicePayment), new { id });
                }
                try
                {
                    var order = await _paypal.CreateOrderAsync(
                        _paypal.ToUsd(invoice.TotalAmount),
                        $"invoice:{id}",
                        $"HOMEmind invoice HM-{id}",
                        Url.Action(nameof(PayPalReturn), "InvoicePayment", new { area = "Individual", id }, Request.Scheme)!,
                        Url.Action(nameof(InvoicePayment), "InvoicePayment", new { area = "Individual", id }, Request.Scheme)!);
                    return Redirect(order.ApproveUrl);
                }
                catch
                {
                    TempData["Error"] = "Could not connect to PayPal. No payment was taken.";
                    return RedirectToAction(nameof(InvoicePayment), new { id });
                }
            }
            return await CompleteCashAsync(id, invoice);
        }

        [HttpGet("invoice-payment/paypal-return")]
        public async Task<IActionResult> PayPalReturn(int id, string token)
        {
            var invoice = await MyInvoices().AsNoTracking().FirstOrDefaultAsync(i => i.ServiceRequestId == id);
            if (invoice == null) return NotFound();
            try
            {
                var capture = await _paypal.CaptureOrderAsync(token);
                var expected = _paypal.ToUsd(invoice.TotalAmount);
                if (!capture.Completed || capture.CustomId != $"invoice:{id}" || capture.Currency != "USD" || Math.Abs(capture.Value - expected) > 0.02m)
                {
                    TempData["Error"] = "PayPal payment could not be verified.";
                    return RedirectToAction(nameof(InvoicePayment), new { id });
                }
                return await CompletePayPalAsync(id, invoice);
            }
            catch
            {
                TempData["Error"] = "PayPal payment could not be confirmed.";
                return RedirectToAction(nameof(InvoicePayment), new { id });
            }
        }

        private async Task<IActionResult> CompleteCashAsync(int id, ServiceInvoice invoice)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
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

        private async Task<IActionResult> CompletePayPalAsync(int id, ServiceInvoice invoice)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var now = DateTime.UtcNow;
            var changed = await MyInvoices().Where(i => i.ServiceInvoiceId == invoice.ServiceInvoiceId && i.Status == "PendingApproval" && i.ServiceRequest.Payment == null)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, "Approved").SetProperty(i => i.ApprovedAt, (DateTime?)now));
            if (changed == 0) return Conflict("Invoice already processed or unavailable.");
            _context.Payments.Add(new Payment { ServiceRequestId = id, Amount = invoice.TotalAmount, PaymentMethod = "PayPal", PaymentStatus = "Paid", PaidAt = now });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(InvoicePayment), new { id });
        }
    }
}
