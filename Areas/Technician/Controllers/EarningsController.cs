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
                p.ServiceRequest.RequestStatus == "Completed" &&
                p.ServiceRequest.Invoice != null && p.ServiceRequest.Invoice.Status == "Approved");
        }

        [HttpGet("technician-earnings")]
        public async Task<IActionResult> Earnings()
        {
            var payments = await MyPayments().AsNoTracking()
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Device)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.User)
                .Include(p => p.ServiceRequest).ThenInclude(r => r.Invoice)
                .OrderByDescending(p => p.PaymentId).ToListAsync();
            return View(payments);
        }

        [HttpPost("technician-earnings/confirm")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceipt(int id)
        {
            var now = DateTime.UtcNow;
            var changed = await MyPayments().Where(p => p.PaymentId == id &&
                p.PaymentMethod == "Cash" && p.PaymentStatus == "Pending" &&
                p.Amount == p.ServiceRequest.Invoice!.TotalAmount)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.PaymentStatus, "Paid")
                    .SetProperty(p => p.PaidAt, (DateTime?)now));
            if (changed == 0)
                TempData["Error"] = "Payment is unavailable or already confirmed.";
            else
                TempData["Success"] = "Cash receipt confirmed successfully.";
            return RedirectToAction(nameof(Earnings));
        }
    }
}
