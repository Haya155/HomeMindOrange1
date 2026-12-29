using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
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
        private readonly InvoiceCheckoutService _checkout;
        public InvoicePaymentController(ApplicationDbContext context, InvoiceCheckoutService checkout) : base(context) { _context = context; _checkout = checkout; }

        private IQueryable<ServiceInvoice> MyInvoices()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _context.ServiceInvoices.Where(i => i.ServiceRequest.UserId == userId && i.ServiceRequest.Device.Company != null && i.ServiceRequest.Device.Company.UserId == userId &&
                (i.ServiceRequest.RequestStatus == "AwaitingPayment" || i.ServiceRequest.RequestStatus == "Completed") && i.ServiceRequest.Technician != null &&
                i.ServiceRequest.Technician.TechnicianType == "Independent");
        }

        [HttpGet("company-invoice-payment")]
        public async Task<IActionResult> InvoicePayment(int id)
        {
            var invoice = await MyInvoices().AsNoTracking().Include(i => i.Items)
                .Include(i => i.ServiceRequest).ThenInclude(r => r.Device)
                .Include(i => i.ServiceRequest).ThenInclude(r => r.Technician).ThenInclude(t => t!.User)
                .Include(i => i.ServiceRequest).ThenInclude(r => r.Payment)
                .Include(i => i.ServiceRequest).ThenInclude(r => r.Device).ThenInclude(d => d.CompanyLocation)
                .Include(i => i.ServiceRequest).ThenInclude(r => r.ProblemReport)
                .Include(i => i.ServiceRequest).ThenInclude(r => r.Estimates)
                .FirstOrDefaultAsync(i => i.ServiceRequestId == id);
            if (invoice == null) return NotFound();
            ViewBag.PayPalAttempt = await _checkout.OpenAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return View(invoice);
        }

        [HttpPost("company-invoice-payment")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InvoicePayment(int id, bool workConfirmed, string paymentMethod, string? signature)
        {
            if (!workConfirmed || paymentMethod is not ("Cash" or "PayPal"))
            {
                TempData["Error"] = "Confirm the completed work and select an available payment method.";
                return RedirectToAction(nameof(InvoicePayment), new { id });
            }
            return await RunPayment(id, async uid => paymentMethod == "Cash"
                ? await _checkout.CashAsync(id, uid, true, signature)
                : await _checkout.StartAsync(id, uid, true,
                    Url.Action(nameof(PayPalReturn), "InvoicePayment", new { area = "Company", id }, Request.Scheme)!,
                    Url.Action(nameof(InvoicePayment), "InvoicePayment", new { area = "Company", id }, Request.Scheme)!, signature));
        }

        [HttpGet("company-invoice-payment/paypal-return")]
        public Task<IActionResult> PayPalReturn(int id, string token) => RunPayment(id,
            uid => _checkout.CompleteAsync(id, uid, true, token));

        [HttpPost("company-invoice-payment/reconcile"), ValidateAntiForgeryToken]
        public Task<IActionResult> Reconcile(int id) => RunPayment(id, async uid =>
        {
            var attempt = await _checkout.OpenAsync(id, uid);
            return attempt?.OrderId is string orderId
                ? await _checkout.CompleteAsync(id, uid, true, orderId)
                : new InvoiceCheckoutService.Result(false, "Resume PayPal to recover order creation, or cancel the attempt.");
        });

        [HttpPost("company-invoice-payment/cancel-paypal"), ValidateAntiForgeryToken]
        public Task<IActionResult> CancelPayPal(int id) => RunPayment(id, async uid =>
        {
            var attempt = await _checkout.OpenAsync(id, uid);
            return attempt?.OrderId is string orderId
                ? await _checkout.CompleteAsync(id, uid, true, orderId, cancel: true)
                : await _checkout.CancelUncreatedAsync(id, uid, true);
        });

        private async Task<IActionResult> RunPayment(int id, Func<string, Task<InvoiceCheckoutService.Result>> action)
        {
            try
            {
                var result = await action(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                TempData[result.Success ? "Success" : "Error"] = result.Message;
                if (result.Redirect != null) return Redirect(result.Redirect);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException or DbUpdateException or System.Data.Common.DbException)
            {
                HttpContext.RequestServices.GetRequiredService<ILogger<InvoicePaymentController>>().LogError(ex, "Invoice payment attempt requires retry for request {RequestId}", id);
                TempData["Error"] = "Payment could not be confirmed. Verify or resume the existing attempt before paying again.";
            }
            return RedirectToAction(nameof(InvoicePayment), new { id });
        }
    }
}
