using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace HomeMindOrange1.Controllers;
[Authorize(Roles = "CompanyAdmin,ServiceCenter")]
public class BusinessApplicationController(ApplicationDbContext db) : Controller
{
    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    [HttpGet("business-application")]
    public async Task<IActionResult> Index()
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.UserId == UserId && c.RequiresVerification);
        var center = await db.ServiceCenters.FirstOrDefaultAsync(c => c.UserId == UserId && c.RequiresVerification);
        if (company == null && center == null) return NotFound();
        ViewBag.Rejected = company?.IsRejected ?? center!.IsRejected;
        ViewBag.Approved = company?.IsApproved ?? center!.IsApproved;
        ViewBag.Reason = company?.RejectionReason ?? center?.RejectionReason;
        ViewBag.BrandNames = await db.Manufacturers.AsNoTracking().ToDictionaryAsync(m => m.ManufacturerId, m => m.Name);
        return View(await db.BusinessVerificationDocuments.Where(d => company != null ? d.CompanyId == company.CompanyId : d.ServiceCenterId == center!.ServiceCenterId).Select(d => new BusinessVerificationDocument { BusinessVerificationDocumentId = d.BusinessVerificationDocumentId, Kind = d.Kind, FileName = d.FileName, ManufacturerId = d.ManufacturerId }).ToListAsync());
    }
    [HttpPost("business-application/resubmit"), ValidateAntiForgeryToken]
    [RequestSizeLimit(75 * 1024 * 1024)]
    public async Task<IActionResult> Resubmit()
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.UserId == UserId && c.RequiresVerification && c.IsRejected && !c.IsApproved);
        var center = await db.ServiceCenters.FirstOrDefaultAsync(c => c.UserId == UserId && c.RequiresVerification && c.IsRejected && !c.IsApproved);
        if (company == null && center == null) return Forbid();
        var docs = await db.BusinessVerificationDocuments.Where(d => company != null ? d.CompanyId == company.CompanyId : d.ServiceCenterId == center!.ServiceCenterId).ToListAsync();
        var form = await Request.ReadFormAsync();
        var changed = false;
        foreach (var doc in docs)
        {
            var file = form.Files.GetFile($"document_{doc.BusinessVerificationDocumentId}");
            if (file == null || file.Length == 0) continue;
            if (file.Length > 5 * 1024 * 1024) return BadRequest("Maximum file size is 5 MB.");
            using var stream = new MemoryStream(); await file.CopyToAsync(stream);
            var bytes = stream.ToArray();
            var mime = Path.GetExtension(file.FileName).ToLowerInvariant() switch
            {
                ".pdf" when bytes.AsSpan().StartsWith("%PDF-"u8) => "application/pdf",
                ".png" when bytes.AsSpan().StartsWith(new byte[] {137,80,78,71,13,10,26,10}) => "image/png",
                ".jpg" or ".jpeg" when bytes.AsSpan().StartsWith(new byte[] {255,216,255}) => "image/jpeg",
                _ => null
            };
            if (mime == null) return BadRequest("Invalid document type.");
            var name = Path.GetFileName(file.FileName);
            doc.FileName = name.Length > 255 ? name[..255] : name;
            doc.Content = bytes; doc.ContentType = mime; doc.UploadedAt = DateTime.UtcNow; doc.IsApproved = false; changed = true;
        }
        if (!changed) return BadRequest("Replace at least one document.");
        if (company != null) { company.IsRejected = false; company.RejectionReason = null; }
        if (center != null) { center.IsRejected = false; center.RejectionReason = null; }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
