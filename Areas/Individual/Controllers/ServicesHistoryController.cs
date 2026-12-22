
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
    public class ServicesHistoryController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ServicesHistoryController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet("services-history/tracking/{id:int}")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Tracking(int id)
        {
            var userId = _userManager.GetUserId(User);
            var request = await _context.ServiceRequests.AsNoTracking()
                .Include(r => r.StatusHistory).Include(r => r.Payment)
                .SingleOrDefaultAsync(r => r.ServiceRequestId == id && r.UserId == userId);
            if (request == null) return NotFound();
            return Json(new { status = request.RequestStatus, payment = request.Payment?.PaymentStatus,
                history = request.StatusHistory.OrderBy(h => h.ChangedAt).Select(h => new { status = h.Status, time = h.ChangedAt.ToString("yyyy-MM-ddTHH:mm:ss") + "Z" }) });
        }

        [HttpGet("services-history/invoice/{id:int}")]
        public async Task<IActionResult> DownloadInvoice(int id)
        {
            var userId = _userManager.GetUserId(User);
            var request = await _context.ServiceRequests.AsNoTracking().Include(r => r.Invoice).ThenInclude(i => i!.Items).Include(r => r.Payment).Include(r => r.Device)
                .SingleOrDefaultAsync(r => r.ServiceRequestId == id && r.UserId == userId);
            if (request?.Invoice == null || request.Payment?.PaymentStatus != "Paid") return NotFound();
            var invoice = request.Invoice;
            var output = new System.Text.StringBuilder();
            output.AppendLine($"HOMEmind Invoice #{invoice.ServiceInvoiceId} / HM-{id}");
            output.AppendLine($"Device: {request.Device.Name}");
            foreach (var item in invoice.Items) output.AppendLine($"{item.Description} | {item.Quantity} x {item.UnitPrice:F2} JOD");
            output.AppendLine($"Total: {invoice.TotalAmount:F2} JOD");
            output.AppendLine($"Paid: {request.Payment.Amount:F2} JOD | {request.Payment.PaymentMethod} | {request.Payment.PaidAt:yyyy-MM-dd}");
            return File(System.Text.Encoding.UTF8.GetBytes(output.ToString()), "text/plain; charset=utf-8", $"HOMEmind-Invoice-{invoice.ServiceInvoiceId}.txt");
        }

        [HttpGet("services-history")]
        public async Task<IActionResult> ServicesHistory()
        {
            var userId = _userManager.GetUserId(User);
            var requests = await _context.ServiceRequests
                .AsNoTracking()
                .Include(r => r.Device).ThenInclude(d => d.Manufacturer)
                .Include(r => r.Technician).ThenInclude(t => t!.User)
                .Include(r => r.ServiceCenter).ThenInclude(c => c!.User)
                .Include(r => r.ProblemReport)
                .Include(r => r.Invoice).ThenInclude(i => i!.Items)
                .Include(r => r.StatusHistory)
                .Include(r => r.Payment)
                .Include(r => r.Review)
                .Include(r => r.WarrantyClaim)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View("~/Areas/Individual/Views/ServicesHistory/ServicesHistory.cshtml", requests);
        }
    }
}
