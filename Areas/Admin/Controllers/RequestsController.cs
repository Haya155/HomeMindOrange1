using HomeMindOrange1.Areas.Admin.Infrastructure;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HomeMindOrange1.Data;

namespace HomeMindOrange1.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class RequestsController : Controller
{
    private readonly ApplicationDbContext _db;

    public RequestsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("admin-requests")]
    public async Task<IActionResult> Requests(string? search, string? status, string? warranty, int pageNumber = 1, bool reports = false)
    {
        var source = _db.ServiceRequests.AsNoTracking();
        ViewBag.PendingReports = await source.CountAsync(r => r.ProblemReport != null && r.ProblemReport.Status == "Pending");
        ViewBag.ReportsOnly = reports;
        if (reports) source = source.Where(r => r.ProblemReport != null && r.ProblemReport.Status == "Pending");
        ViewBag.Total = await source.CountAsync();
        ViewBag.Pending = await source.CountAsync(r => r.RequestStatus == "Pending");
        ViewBag.InProgress = await source.CountAsync(r => r.RequestStatus == "InProgress");
        ViewBag.Completed = await source.CountAsync(r => r.RequestStatus == "Completed");
        ViewBag.Cancelled = await source.CountAsync(r => r.RequestStatus == "Cancelled");
        ViewBag.Statuses = await source.Select(r => r.RequestStatus).Distinct().OrderBy(s => s).ToListAsync();
        ViewBag.Warranties = await source.Select(r => r.WarrantyStatus).Distinct().OrderBy(s => s).ToListAsync();
        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.Warranty = warranty;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpper();
            var reference = term.TrimStart('#');
            if (reference.StartsWith("HM-")) reference = reference[3..];
            if (reference.Length == 0) reference = term;
            source = source.Where(r => r.ServiceRequestId.ToString().Contains(reference)
                || r.User.FullName.ToUpper().Contains(term)
                || (r.Device.Company != null && r.Device.Company.Name.ToUpper().Contains(term))
                || r.ProblemTitle.ToUpper().Contains(term));
        }
        if (!string.IsNullOrEmpty(status)) source = source.Where(r => r.RequestStatus == status);
        if (!string.IsNullOrEmpty(warranty)) source = source.Where(r => r.WarrantyStatus == warranty);
        var paged = await this.PageAsync(source.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ServiceRequestId), pageNumber);
        return View(await paged.Include(r => r.User)
            .Include(r => r.Device).ThenInclude(d => d.Company)
            .Include(r => r.Device).ThenInclude(d => d.Category)
            .Include(r => r.Technician).ThenInclude(t => t!.User)
            .Include(r => r.ServiceCenter)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.ServiceRequestId).ToListAsync());
    }

    [HttpGet("admin-request-details")]
    public async Task<IActionResult> RequestDetails(int? id)
    {
        if (!id.HasValue) return RedirectToAction(nameof(Requests));
        var item = await _db.ServiceRequests.AsNoTracking().Include(r => r.User)
            .Include(r => r.Device).ThenInclude(d => d.Company)
            .Include(r => r.Device).ThenInclude(d => d.Category)
            .Include(r => r.Technician).ThenInclude(t => t!.User)
            .Include(r => r.ServiceCenter).Include(r => r.StatusHistory)
            .Include(r => r.Payment).Include(r => r.Invoice).Include(r => r.ProblemReport)
            .SingleOrDefaultAsync(r => r.ServiceRequestId == id.Value);
        return item == null ? NotFound() : View(item);
    }
    [HttpPost("admin-requests/resolve-company-report")]
    [HttpPost("admin-requests/resolve-report")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveReport(int id, string decision, string resolution, bool noOutstandingCharges,
        [FromServices] AuditLogService audit)
    {
        if (decision is not ("Cancel" or "Resolve") || string.IsNullOrWhiteSpace(resolution) || resolution.Trim().Length > 2000)
            return BadRequest("Record a resolution of up to 2000 characters.");
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT ServiceRequestId FROM dbo.ServiceRequests WITH (UPDLOCK, HOLDLOCK) WHERE ServiceRequestId = {id}");
        var request = await _db.ServiceRequests.Include(r => r.ProblemReport).Include(r => r.Technician).Include(r => r.Device).Include(r => r.ServiceCenter)
            .SingleOrDefaultAsync(r => r.ServiceRequestId == id);
        if (request?.ProblemReport == null || request.ProblemReport.Status != "Pending") return NotFound();
        var before = new { request.RequestStatus, ReportStatus = request.ProblemReport.Status };
        if (decision == "Cancel")
        {
            // Cancellation after a visit is an explicit administrator adjudication, never a customer shortcut.
            if (!noOutstandingCharges || request.RequestStatus is not ("Pending" or "Assigned" or "WaitingApproval" or "InProgress") ||
                await _db.ServiceInvoices.AnyAsync(i => i.ServiceRequestId == id) || await _db.Payments.AnyAsync(p => p.ServiceRequestId == id) ||
                await _db.InvoicePaymentAttempts.AnyAsync(p => p.ServiceRequestId == id && p.IsOpen))
                return Conflict("Resolve outstanding work and charges before cancellation. Existing invoices/payments are preserved.");
            request.RequestStatus = "Cancelled";
            await _db.ServiceEstimates.Where(e => e.ServiceRequestId == id && e.Status == "Pending")
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.Status, "Rejected").SetProperty(e => e.RespondedAt, (DateTime?)DateTime.UtcNow));
            _db.RequestStatusHistories.Add(new RequestStatusHistory { ServiceRequestId = id, Status = "Cancelled", Notes = "Administrator cancellation after review: " + resolution.Trim() });
            var provider = request.ServiceCenter?.UserId ?? request.Technician?.UserId;
            if (provider != null) _db.Notifications.Add(new Notification { UserId = provider, Title = "Request cancelled", Message = "Administrator cancelled HM-" + id, TargetUrl = request.ServiceCenterId.HasValue ? "/service-center-requests" : "/technician-active-services" });
        }
        request.ProblemReport.Status = "Resolved";
        request.ProblemReport.ResolutionNotes = resolution.Trim(); request.ProblemReport.ResolvedAt = DateTime.UtcNow;
        _db.Notifications.Add(new Notification { UserId = request.UserId, Title = "Problem report resolved", Message = "HM-" + id + ": " + resolution.Trim(), TargetUrl = request.Device.CompanyId.HasValue ? "/company-requests?requestId=" + id : "/services-history?details=" + id });
        audit.Stage(User, decision == "Cancel" ? "RequestCancelled" : "ReportResolved", "ServiceRequest", id, "Service report resolution saved.", before, new { request.RequestStatus, ReportStatus = request.ProblemReport.Status });
        await _db.SaveChangesAsync(); await tx.CommitAsync();
        TempData["Success"] = "Report resolved.";
        return RedirectToAction(nameof(RequestDetails), new { id });
    }
}
