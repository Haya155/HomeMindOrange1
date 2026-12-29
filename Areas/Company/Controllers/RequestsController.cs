using HomeMindOrange1.Services;
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace HomeMindOrange1.Areas.Company.Controllers;

[Area("Company")]
[Authorize(Roles = "CompanyAdmin")]
public class RequestsController(ApplicationDbContext db) : CompanyControllerBase(db)
{
    [HttpGet("company-requests/tracking/{id:int}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Tracking(int id)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var request = await Db.ServiceRequests.AsNoTracking().Include(r => r.Estimates).Include(r => r.Invoice).Include(r => r.Payment).Include(r => r.StatusHistory)
            .SingleOrDefaultAsync(r => r.ServiceRequestId == id && r.UserId == uid && r.Device.Company != null && r.Device.Company.UserId == uid);
        if (request == null) return NotFound();
        return Json(new { status = request.RequestStatus, stage = MaintenanceWorkflow.Stage(request), version = MaintenanceWorkflow.Version(request), payment = request.Payment?.PaymentStatus });
    }
    [HttpGet("company-requests")]
    public async Task<IActionResult> Requests(int? locationId, string? status, string? search, int? requestId, int pageNumber = 1, DateTime? from = null, DateTime? to = null)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var query = Db.ServiceRequests.AsNoTracking()
            .Where(r => r.Device.Company != null && r.Device.Company.UserId == id && r.UserId == id && (!locationId.HasValue || r.Device.CompanyLocationId == locationId));
        if (!ModelState.IsValid || from?.Date == DateTime.MinValue.Date || to?.Date == DateTime.MaxValue.Date || (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date)) return BadRequest("Invalid date range.");
        if (requestId.HasValue) { query = query.Where(r => r.ServiceRequestId == requestId); status = null; }
        else {
            status ??= "active";
            if (from.HasValue) query = query.Where(r => (status == "completed" ? r.CompletedAt : r.CreatedAt) >= from.Value.Date.AddHours(-3));
            if (to.HasValue) query = query.Where(r => (status == "completed" ? r.CompletedAt : r.CreatedAt) < to.Value.Date.AddDays(1).AddHours(-3));
        }
        ViewBag.From = from?.ToString("yyyy-MM-dd"); ViewBag.To = to?.ToString("yyyy-MM-dd");
        if (status == "active") query = query.Where(r => r.RequestStatus == "Pending" || r.RequestStatus == "Assigned" || r.RequestStatus == "InProgress" || (r.RequestStatus == "WaitingApproval" || r.RequestStatus == "AwaitingPayment") || r.RequestStatus == "Escalated");
        else if (status == "approval") query = query.Where(r => r.RequestStatus == "WaitingApproval");
        else if (status == "payment") query = query.Where(r => r.Invoice != null && r.RequestStatus == "AwaitingPayment");
        else if (status == "completed") query = query.Where(r => r.RequestStatus == "Completed");
        else if (status == "closed") query = query.Where(r => r.RequestStatus == "Cancelled" || r.RequestStatus == "Rejected");
        if (!requestId.HasValue && !string.IsNullOrWhiteSpace(search)) { var term = search.Trim(); var number = term.StartsWith("HM-", StringComparison.OrdinalIgnoreCase) ? term[3..] : term; var parsed = int.TryParse(number, out var refId); query = query.Where(r => (parsed && r.ServiceRequestId == refId) || r.Device.Name.Contains(term) || r.ProblemTitle.Contains(term)); }
        ViewBag.TotalPaid = await query.Where(r => r.Payment != null && r.Payment.PaymentStatus == "Paid").SumAsync(r => (decimal?)r.Payment!.Amount) ?? 0m;
        var ordered = status == "completed" ? query.OrderByDescending(r => r.CompletedAt ?? r.CreatedAt) : query.OrderByDescending(r => r.CreatedAt);
        var pageQuery = await CompanyPaging.Apply(ordered.ThenByDescending(r => r.ServiceRequestId), ViewData, requestId.HasValue ? 1 : pageNumber);
        var requests = await pageQuery
            .Include(r => r.Device).ThenInclude(d => d.CompanyLocation)
            .Include(r => r.Technician).ThenInclude(t => t!.User)
            .Include(r => r.ServiceCenter).Include(r => r.Invoice).Include(r => r.Payment)
            .Include(r => r.Estimates).Include(r => r.ProblemReport).Include(r => r.WarrantyClaim).Include(r => r.StatusHistory).Include(r => r.Review).AsSplitQuery().ToListAsync();
        if (requestId.HasValue && requests.Count == 0) return NotFound();
        ViewBag.RequestDetail = requestId.HasValue; ViewBag.Search = search; ViewBag.Status = status;
        ViewBag.BranchOptions = await Db.CompanyLocations.AsNoTracking().Where(l => l.Company.UserId == id).OrderBy(l => l.Name).ToListAsync();
        ViewBag.SelectedBranch = locationId;
        return View(requests);
    }
    [HttpPost("company-requests/review"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, int rating, string? comment, int? locationId)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!ModelState.IsValid || rating is < 1 or > 5 || comment?.Length > 600) return BadRequest("Invalid review.");
        var r = await Db.ServiceRequests.Include(r => r.Payment).Include(r => r.Review).Include(r => r.Technician)
            .SingleOrDefaultAsync(r => r.ServiceRequestId == id && r.UserId == uid && r.Device.Company != null && r.Device.Company.UserId == uid);
        if (r == null) return NotFound();
        if (r.RequestStatus != "Completed" || r.TechnicianId == null || r.Payment?.PaymentStatus != "Paid") return BadRequest("Only completed paid services can be reviewed.");
        if (r.Review == null) {
            Db.Reviews.Add(new HomeMindOrange1.Models.Review { ServiceRequestId = id, Rating = rating, Comment = comment?.Trim(), CreatedAt = DateTime.UtcNow });
            if (!string.IsNullOrEmpty(r.Technician?.UserId)) Db.Notifications.Add(new Notification { UserId = r.Technician.UserId, Title = "Customer feedback received", Message = $"You received a {rating}/5 rating for HM-{id}.", TargetUrl = "/technician-history" });
            try { await Db.SaveChangesAsync(); }
            catch (DbUpdateException) { if (!await Db.Reviews.AsNoTracking().AnyAsync(x => x.ServiceRequestId == id)) throw; }
        }
        TempData["Success"] = "Review saved.";
        return RedirectToAction(nameof(Requests), new { requestId = id, locationId });
    }
    [HttpPost("company-requests/report-problem"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportProblem(int id, string details, int? locationId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(details) || details.Trim().Length > 2000)
        { TempData["Error"] = "Enter a description of up to 2000 characters."; return RedirectToAction(nameof(Requests), new { locationId }); }
        await using var tx = await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var request = await Db.ServiceRequests.Include(r => r.ProblemReport).SingleOrDefaultAsync(r =>
            r.ServiceRequestId == id && r.UserId == userId && r.Device.Company != null && r.Device.Company.UserId == userId);
        if (request == null) return NotFound();
        if (request.ServiceCenterId != null || request.TechnicianId == null ||
            (request.RequestStatus != "Pending" && request.RequestStatus != "Assigned" && request.RequestStatus != "WaitingApproval" && request.RequestStatus != "InProgress" && request.RequestStatus != "AwaitingPayment" && request.RequestStatus != "Completed") || request.ProblemReport != null)
        { TempData["Error"] = "This request is not eligible for a new problem report."; return RedirectToAction(nameof(Requests), new { locationId }); }
        Db.ServiceProblemReports.Add(new ServiceProblemReport { ServiceRequestId = id, ProblemType = request.RequestStatus is "AwaitingPayment" or "Completed" ? "Work or invoice issue" : "Technician not responding", Details = details.Trim(), Status = "Pending" });
        var admins = await (from u in Db.UserRoles join role in Db.Roles on u.RoleId equals role.Id where role.Name == "Admin" select u.UserId).Distinct().ToListAsync();
        foreach (var admin in admins) Db.Notifications.Add(new Notification { UserId = admin, Title = "Company problem report", Message = "Review request HM-" + id, TargetUrl = "/admin-requests?search=HM-" + id });
        await Db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Success"] = "Problem reported to the administrator.";
        return RedirectToAction(nameof(Requests), new { locationId, requestId = id });
    }
}
