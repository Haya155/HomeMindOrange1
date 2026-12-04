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
    public async Task<IActionResult> Requests(string? search, string? status, string? warranty)
    {
        var source = _db.ServiceRequests.AsNoTracking();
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
            source = source.Where(r => r.ServiceRequestId.ToString().Contains(reference)
                || r.User.FullName.ToUpper().Contains(term)
                || (r.Device.Company != null && r.Device.Company.Name.ToUpper().Contains(term))
                || r.ProblemTitle.ToUpper().Contains(term));
        }
        if (!string.IsNullOrEmpty(status)) source = source.Where(r => r.RequestStatus == status);
        if (!string.IsNullOrEmpty(warranty)) source = source.Where(r => r.WarrantyStatus == warranty);
        return View(await source.Include(r => r.User)
            .Include(r => r.Device).ThenInclude(d => d.Company)
            .Include(r => r.Device).ThenInclude(d => d.Category)
            .Include(r => r.Technician).ThenInclude(t => t!.User)
            .Include(r => r.ServiceCenter).Include(r => r.StatusHistory)
            .Include(r => r.Payment).Include(r => r.Invoice)
            .OrderByDescending(r => r.CreatedAt).ToListAsync());
    }

    [HttpGet("admin-request-details")]
    public IActionResult RequestDetails(int? id)
    {
        return RedirectToAction(nameof(Requests), new { search = id });
    }
}
