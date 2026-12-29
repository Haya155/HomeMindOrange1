using HomeMindOrange1.Services;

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
                .Include(r => r.StatusHistory).Include(r => r.Estimates).Include(r => r.Invoice).Include(r => r.Payment)
                .SingleOrDefaultAsync(r => r.ServiceRequestId == id && r.UserId == userId);
            if (request == null) return NotFound();
            return Json(new { status = request.RequestStatus, stage = MaintenanceWorkflow.Stage(request), version = MaintenanceWorkflow.Version(request), payment = request.Payment?.PaymentStatus,
                history = request.StatusHistory.OrderBy(h => h.ChangedAt).Select(h => new { status = h.Status, time = h.ChangedAt.ToString("yyyy-MM-ddTHH:mm:ss") + "Z" }) });
        }

        [HttpGet("services-history/invoice/{id:int}")]
        public async Task<IActionResult> DownloadInvoice(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (!await _context.ServiceRequests.AnyAsync(r => r.ServiceRequestId == id && r.UserId == userId && r.Device.UserId == userId && r.Device.CompanyId == null && r.Invoice != null)) return NotFound();
            return Redirect(Url.Content("~/service-invoice/" + id + ".pdf"));
        }

        [HttpGet("services-history")]
        public async Task<IActionResult> ServicesHistory(int currentPage = 1, int completedPage = 1, int closedPage = 1, int? details = null, int? deviceId = null, string? filter = null)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();
            var all = _context.ServiceRequests.AsNoTracking().Where(r => r.UserId == userId);
            if (deviceId.HasValue) all = all.Where(r => r.DeviceId == deviceId.Value);
            filter = details.HasValue ? "all" : (filter is "completed" or "payment" ? filter : "all");
            ViewData["HistoryFilter"] = filter;
            ViewData["HistoryDeviceId"] = deviceId;
            ViewBag.Pending = await all.CountAsync(r => r.RequestStatus == "Pending" || r.RequestStatus == "Escalated");
            ViewBag.Active = await all.CountAsync(r => r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" || (r.RequestStatus == "WaitingApproval" || r.RequestStatus == "AwaitingPayment"));
            ViewBag.Completed = await all.CountAsync(r => r.RequestStatus == "Completed");
            ViewBag.TotalSpent = await all.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid").SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0m;
            if (filter == "completed")
            {
                var completedRecords = all.Where(r => r.RequestStatus == "Completed");
                ViewBag.Invoiced = await completedRecords.SumAsync(r => r.Invoice == null ? 0m : r.Invoice.TotalAmount);
                ViewBag.InvoiceItems = await completedRecords.Where(r => r.Invoice != null).SelectMany(r => r.Invoice!.Items).CountAsync();
                ViewBag.DevicesServiced = await completedRecords.Select(r => r.DeviceId).Distinct().CountAsync();
            }
            // Existing History & invoices deep links must still find older requests after pagination.
            if (details.HasValue)
            {
                var target = await all.FirstOrDefaultAsync(r => r.ServiceRequestId == details.Value);
                if (target == null) return NotFound();
                if (target.RequestStatus == "Completed" && !Request.Query.ContainsKey("completedPage"))
                {
                    var date = target.CompletedAt ?? target.CreatedAt;
                    completedPage = 1 + await all.CountAsync(r => r.RequestStatus == "Completed" &&
                        ((r.CompletedAt ?? r.CreatedAt) > date ||
                         ((r.CompletedAt ?? r.CreatedAt) == date && r.ServiceRequestId > target.ServiceRequestId))) / IndividualPaging.Size;
                }
                else if ((target.RequestStatus == "Cancelled" || target.RequestStatus == "Rejected") && !Request.Query.ContainsKey("closedPage"))
                    closedPage = 1 + await all.CountAsync(r => (r.RequestStatus == "Cancelled" || r.RequestStatus == "Rejected") &&
                        (r.CreatedAt > target.CreatedAt || (r.CreatedAt == target.CreatedAt && r.ServiceRequestId > target.ServiceRequestId))) / IndividualPaging.Size;
                else if (target.RequestStatus != "Completed" && target.RequestStatus != "Cancelled" && target.RequestStatus != "Rejected" && !Request.Query.ContainsKey("currentPage"))
                    currentPage = 1 + await all.CountAsync(r => r.RequestStatus != "Completed" && r.RequestStatus != "Cancelled" && r.RequestStatus != "Rejected" &&
                        (r.CreatedAt > target.CreatedAt || (r.CreatedAt == target.CreatedAt && r.ServiceRequestId > target.ServiceRequestId))) / IndividualPaging.Size;
            }
            var visible = all;
            if (filter == "payment")
                visible = visible.Where(r => (r.RequestStatus == "AwaitingPayment" || r.RequestStatus == "Completed") && r.Invoice != null && (r.Payment == null || r.Payment.PaymentStatus != "Paid"));
            else if (filter == "completed")
                visible = visible.Where(r => r.RequestStatus == "Completed");
            var current = await IndividualPaging.Apply(visible.Where(r => r.RequestStatus != "Completed" && r.RequestStatus != "Cancelled" && r.RequestStatus != "Rejected").OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ServiceRequestId), ViewData, currentPage, "currentPage");
            var completed = await IndividualPaging.Apply(visible.Where(r => r.RequestStatus == "Completed").OrderByDescending(r => r.CompletedAt ?? r.CreatedAt).ThenByDescending(r => r.ServiceRequestId), ViewData, completedPage, "completedPage");
            var closed = await IndividualPaging.Apply(visible.Where(r => r.RequestStatus == "Cancelled" || r.RequestStatus == "Rejected").OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ServiceRequestId), ViewData, closedPage, "closedPage");
            var ids = (await current.Select(r => r.ServiceRequestId).ToListAsync()).Concat(await completed.Select(r => r.ServiceRequestId).ToListAsync()).Concat(await closed.Select(r => r.ServiceRequestId).ToListAsync()).ToList();
            var requests = await all.Where(r => ids.Contains(r.ServiceRequestId))
                .Include(r => r.Device).ThenInclude(d => d.Manufacturer)
                .Include(r => r.Technician).ThenInclude(t => t!.User)
                .Include(r => r.ServiceCenter).ThenInclude(c => c!.User)
                .Include(r => r.ProblemReport).Include(r => r.Invoice).ThenInclude(i => i!.Items)
                .Include(r => r.StatusHistory).Include(r => r.Estimates).Include(r => r.Payment).Include(r => r.Review).Include(r => r.WarrantyClaim)
                .AsSplitQuery().OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ServiceRequestId).ToListAsync();
            return View("~/Areas/Individual/Views/ServicesHistory/ServicesHistory.cshtml", requests);
        }
    }
}
