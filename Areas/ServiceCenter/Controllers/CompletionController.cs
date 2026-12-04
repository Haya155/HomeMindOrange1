using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers;

[Area("ServiceCenter")]
[Authorize(Roles = "ServiceCenter")]
public class CompletionController : Controller
{
    private readonly ApplicationDbContext _context;
    public CompletionController(ApplicationDbContext context) => _context = context;

    private Task<ServiceRequest?> FindRequest(int requestId, string status)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return _context.ServiceRequests.Include(r => r.Device)
            .FirstOrDefaultAsync(r => r.ServiceRequestId == requestId && r.ServiceCenter != null &&
                r.ServiceCenter.UserId == userId && r.RequestStatus == status && r.TechnicianId != null &&
                r.WarrantyClaim != null && r.WarrantyClaim.Status == "Approved" && r.WarrantyStatus == "UnderWarranty");
    }

    [HttpPost("service-center-completion/start")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int requestId)
    {
        var r = await FindRequest(requestId, "Assigned");
        if (r == null) return NotFound();
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var changed = await _context.ServiceRequests.Where(x => x.ServiceRequestId == requestId && x.ServiceCenterId == r.ServiceCenterId && x.RequestStatus == "Assigned")
            .ExecuteUpdateAsync(x => x.SetProperty(y => y.RequestStatus, "InProgress"));
        if (changed == 0) return Conflict();
        r.RequestStatus = "InProgress";
        _context.RequestStatusHistories.Add(new RequestStatusHistory { ServiceRequestId = requestId, Status = "InProgress", Notes = "Warranty service started." });
        _context.Notifications.Add(new Notification { UserId = r.UserId, Title = "Warranty service started", Message = "Your device is being repaired.", TargetUrl = r.Device.CompanyId.HasValue ? "/company-requests" : "/services-history" });
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Redirect("/service-center-requests");
    }

    [HttpGet("service-center-completion")]
    public async Task<IActionResult> Completion(int requestId)
    {
        if (requestId == 0) return Redirect("/service-center-requests");
        var r = await FindRequest(requestId, "InProgress");
        return r == null ? NotFound() : View(r);
    }

    [HttpPost("service-center-completion")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Completion(int requestId, string fault, string work, string? parts, bool tested)
    {
        var r = await FindRequest(requestId, "InProgress");
        if (r == null) return NotFound();
        if (!tested || string.IsNullOrWhiteSpace(fault) || string.IsNullOrWhiteSpace(work) || fault.Length > 200 || work.Length > 500 || (parts?.Length ?? 0) > 200)
        {
            TempData["Error"] = "Enter the service details and confirm testing.";
            return View(r);
        }
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var changed = await _context.ServiceRequests.Where(x => x.ServiceRequestId == requestId && x.ServiceCenterId == r.ServiceCenterId && x.RequestStatus == "InProgress")
            .ExecuteUpdateAsync(x => x.SetProperty(y => y.RequestStatus, "Completed"));
        if (changed == 0) return Conflict();
        r.RequestStatus = "Completed";
        r.CompletedAt = DateTime.UtcNow;
        _context.RequestStatusHistories.Add(new RequestStatusHistory { ServiceRequestId = requestId, Status = "Completed", Notes = $"Problem: {fault.Trim()} | Work: {work.Trim()} | Parts: {parts?.Trim() ?? "None"} | Device tested." });
        _context.Notifications.Add(new Notification { UserId = r.UserId, Title = "Warranty service completed", Message = "Your warranty repair is complete. No payment is required.", TargetUrl = r.Device.CompanyId.HasValue ? "/company-requests" : "/services-history" });
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Warranty service completed successfully.";
        return Redirect("/service-center-requests");
    }
}
