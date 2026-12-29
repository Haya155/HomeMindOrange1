
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HomeMindOrange1.ViewModels;
using Microsoft.EntityFrameworkCore;


namespace HomeMindOrange1.Areas.Individual.Controllers
{
    [Area("Individual")]
    [Authorize(Roles = "Individual")]
    public class PaymentReceiptController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        public PaymentReceiptController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        { _context = context; _userManager = userManager; }

        [HttpGet("payment-receipt")]
        public async Task<IActionResult> PaymentReceipt(int? id)
        {
            if (!id.HasValue) return RedirectToAction("ServicesHistory", "ServicesHistory");
            var userId = _userManager.GetUserId(User);
            var request = await _context.ServiceRequests.AsNoTracking()
                .Include(r => r.Device).Include(r => r.Payment).Include(r => r.Invoice)
                .Include(r => r.Technician).ThenInclude(t => t!.User)
                .Include(r => r.ProblemReport).Include(r => r.Review)
                .SingleOrDefaultAsync(r => r.ServiceRequestId == id && r.UserId == userId && (r.RequestStatus == "Completed" || r.RequestStatus == "AwaitingPayment"));
            if (request?.Payment == null || request.Invoice == null) return NotFound();
            if (request.Payment.PaymentStatus != "Paid" || request.RequestStatus != "Completed") return RedirectToAction("InvoicePayment", "InvoicePayment", new { id });
            return View(request);
        }
    }
}
