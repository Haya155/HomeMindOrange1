using HomeMindOrange1.Services;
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
    public class EarningsController : TechnicianControllerBase
    {
        private readonly ApplicationDbContext _context;

        public EarningsController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager)
            : base(context, signInManager)
        {
            _context = context;
        }

        private IQueryable<Payment> MyPayments()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _context.Payments.Where(p => p.ServiceRequest.Technician != null &&
                p.ServiceRequest.Technician.UserId == userId &&
                p.ServiceRequest.Technician.TechnicianType == "Independent" &&
                p.ServiceRequest.Technician.IsApproved && !p.ServiceRequest.Technician.IsRejected &&
                (p.ServiceRequest.RequestStatus == "Completed" || p.ServiceRequest.RequestStatus == "AwaitingPayment") &&
                p.ServiceRequest.Invoice != null && p.ServiceRequest.Invoice.Status == "Approved");
        }

        [HttpGet("technician-earnings")]
        public async Task<IActionResult> Earnings(string? payment = null, int pageNumber = 1)
        {
            IQueryable<Payment> query = MyPayments().AsNoTracking()
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Device)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.User)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Invoice);
            var now = DateTime.UtcNow.AddHours(3);
            var monthStart = new DateTime(now.Year, now.Month, 1).AddHours(-3);
            var monthEnd = new DateTime(now.Year, now.Month, 1).AddMonths(1).AddHours(-3);
            var paid = query.Where(p => p.PaymentStatus == "Paid");
            ViewData["PaidTotal"] = await paid.SumAsync(p => (decimal?)p.Amount) ?? 0m;
            ViewData["MonthTotal"] = await paid.Where(p => p.PaidAt >= monthStart && p.PaidAt < monthEnd).SumAsync(p => (decimal?)p.Amount) ?? 0m;
            ViewData["PendingTotal"] = await query.Where(p => p.PaymentStatus == "Pending").SumAsync(p => (decimal?)p.Amount) ?? 0m;
            ViewData["PaidCount"] = await paid.CountAsync();
            if (payment is "Paid" or "Pending") query = query.Where(p => p.PaymentStatus == payment);
            var paged = await IndividualPaging.Apply(query.OrderByDescending(p => p.PaymentId), ViewData, pageNumber);
            var payments = await paged.ToListAsync();
            return View(payments);
        }

        [HttpPost("technician-earnings/confirm")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceipt(int id, string? signature)
        {
            var requestId = await MyPayments().Where(p => p.PaymentId == id).Select(p => (int?)p.ServiceRequestId).SingleOrDefaultAsync();
            if (!requestId.HasValue) return NotFound();
            await using var tx = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            // Match checkout's lock order: invoice -> request/payment. A duplicate receipt cannot close twice.
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT ServiceInvoiceId FROM dbo.ServiceInvoices WITH (UPDLOCK,HOLDLOCK) WHERE ServiceRequestId = {requestId.Value}");
            var now = DateTime.UtcNow;
            var payment = await MyPayments().Include(p => p.ServiceRequest).ThenInclude(r => r.Invoice)
                .SingleOrDefaultAsync(p => p.PaymentId == id);
            if (payment == null || payment.ServiceRequest.RequestStatus != "AwaitingPayment" ||
                payment.Amount != payment.ServiceRequest.Invoice!.TotalAmount)
                return BadRequest("Payment unavailable.");
            var invoice = payment.ServiceRequest.Invoice!;
            var cash = payment.PaymentMethod == "Cash" && payment.PaymentStatus == "Pending";
            var verifiedOnline = payment.PaymentMethod == "PayPal" && payment.PaymentStatus == "Paid" &&
                invoice.CustomerSignedAt.HasValue && invoice.TechnicianSignedAt == null;
            if (!cash && !verifiedOnline) return BadRequest("Payment is unavailable or already confirmed.");
            if (invoice.CustomerSignedAt.HasValue)
            {
                if (!InvoiceCheckoutService.ValidSignature(signature))
                {
                    TempData["Error"] = "Enter your signature to finalize the invoice.";
                    return RedirectToAction(nameof(Earnings));
                }
                invoice.TechnicianSignature = signature!.Trim(); invoice.TechnicianSignedAt = now;
            }
            if (cash) { payment.PaymentStatus = "Paid"; payment.PaidAt = now; }
            await _context.SaveChangesAsync(); // Persist both signatures and payment under the invoice lock before closing.
            await MaintenanceSettlement.CloseAsync(_context, requestId.Value, now);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Payment confirmed and service request finalized.";
            await tx.CommitAsync();
            return RedirectToAction(nameof(Earnings));
        }
    }
}
