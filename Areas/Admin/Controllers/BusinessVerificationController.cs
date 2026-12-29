using HomeMindOrange1.Areas.Admin.Infrastructure;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class BusinessVerificationController(ApplicationDbContext db, HomeMindOrange1.Services.IEmailService email) : Controller
{
    [HttpGet("admin-business-verification")]
    public async Task<IActionResult> Index(int pageNumber = 1)
    {
        var companies = db.Companies.AsNoTracking().Where(c => c.RequiresVerification);
        var centers = db.ServiceCenters.AsNoTracking().Where(c => c.RequiresVerification);
        int companyCount = await companies.CountAsync();
        int total = companyCount + await centers.CountAsync();
        int current = AdminPaging.Set(this, total, pageNumber);
        int skip = (current - 1) * AdminPaging.Size;
        var companyRows = await companies.OrderBy(c => c.CompanyId).Skip(skip).Take(AdminPaging.Size).ToListAsync();
        ViewBag.Companies = companyRows;
        ViewBag.Centers = await centers.OrderBy(c => c.ServiceCenterId).Skip(Math.Max(0, skip - companyCount)).Take(AdminPaging.Size - companyRows.Count).ToListAsync();
        return View();
    }

    [HttpGet("admin-business-verification/review")]
    public async Task<IActionResult> Review(string kind, int id)
    {
        if (kind != "company" && kind != "agent") return BadRequest();
        ViewBag.Kind = kind; ViewBag.Id = id;
        ViewBag.Company = kind == "company" ? await db.Companies.FindAsync(id) : null;
        ViewBag.Center = kind == "agent" ? await db.ServiceCenters.FindAsync(id) : null;
        if (ViewBag.Company == null && ViewBag.Center == null) return NotFound();
        ViewBag.BrandNames = await db.Manufacturers.AsNoTracking().ToDictionaryAsync(m => m.ManufacturerId, m => m.Name);
        return View(await db.BusinessVerificationDocuments.AsNoTracking().Where(d => kind == "company" ? d.CompanyId == id : d.ServiceCenterId == id).Select(d => new BusinessVerificationDocument { BusinessVerificationDocumentId = d.BusinessVerificationDocumentId, Kind = d.Kind, FileName = d.FileName, ManufacturerId = d.ManufacturerId }).ToListAsync());
    }

    [HttpGet("admin-business-verification/document/{id:int}")]
    public async Task<IActionResult> Document(int id)
    {
        var document = await db.BusinessVerificationDocuments.AsNoTracking().SingleOrDefaultAsync(d => d.BusinessVerificationDocumentId == id);
        if (document == null) return NotFound();
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(document.Content, "application/octet-stream", document.FileName);
    }

    [HttpPost("admin-business-verification/decision"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Decision(string kind, int id, bool approve, string? reason, [FromServices] AuditLogService audit)
    {
        if (kind != "company" && kind != "agent") return BadRequest();
        if (!approve && string.IsNullOrWhiteSpace(reason)) return BadRequest("Rejection reason required.");
        var company = kind == "company" ? await db.Companies.Include(c => c.User).SingleOrDefaultAsync(c => c.CompanyId == id) : null;
        var center = kind == "agent" ? await db.ServiceCenters.Include(c => c.User).Include(c => c.Brands).SingleOrDefaultAsync(c => c.ServiceCenterId == id) : null;
        if (company == null && center == null) return NotFound();
        if (company?.RequiresVerification != true && center?.RequiresVerification != true) return BadRequest();
        if (company?.IsApproved == true || center?.IsApproved == true) return BadRequest("Already approved.");
        var documents = await db.BusinessVerificationDocuments.Where(d => kind == "company" ? d.CompanyId == id : d.ServiceCenterId == id).ToListAsync();
        if (approve)
        {
            if (!(company?.User.EmailConfirmed ?? center?.User.EmailConfirmed ?? false)) return BadRequest("Email must be verified first.");
            if (!documents.Any(d => d.Kind == "BusinessRegistration") || !documents.Any(d => d.Kind == "RepresentativeAuthorization")) return BadRequest("Missing required documents.");
            if (center != null && (!documents.Any(d => d.Kind == "BusinessLicense") || !center.Brands.Any() || center.Brands.Any(b => !documents.Any(d => d.Kind == "BrandAuthorization" && d.ManufacturerId == b.ManufacturerId)))) return BadRequest("Missing brand or license documents.");
            var exists = await db.ProviderSubscriptions.AnyAsync(s => kind == "company" ? s.CompanyId == id : s.ServiceCenterId == id);
            if (!exists)
            {
                var provider = kind == "company" ? "Company" : "ServiceCenter";
                var plan = await db.ProviderPlans.FirstOrDefaultAsync(p => p.ProviderType == provider && p.IsActive);
                if (plan == null) return BadRequest("No active plan.");
                var now = DateTime.UtcNow;
                db.ProviderSubscriptions.Add(new ProviderSubscription { CompanyId = company?.CompanyId, ServiceCenterId = center?.ServiceCenterId, ProviderPlanId = plan.ProviderPlanId, StartDate = now, TrialEndDate = now.AddDays(plan.TrialDays), IsActive = true });
            }
        }
        var before = new { IsApproved = company?.IsApproved ?? center!.IsApproved, IsRejected = company?.IsRejected ?? center!.IsRejected };
        if (company != null) { company.IsApproved = approve; company.IsRejected = !approve; company.RejectionReason = approve ? null : reason; if (approve) company.ApprovedAt ??= DateTime.UtcNow; }
        if (center != null) { center.IsApproved = approve; center.IsRejected = !approve; center.RejectionReason = approve ? null : reason; if (approve) center.ApprovedAt ??= DateTime.UtcNow; }
        foreach (var document in documents) document.IsApproved = approve;
        db.Notifications.Add(new Notification { UserId = company?.UserId ?? center!.UserId, Title = "Business verification / اعتماد المنشأة", Message = approve ? "Approved / تمت الموافقة" : "Changes required / مطلوب تعديل: " + reason, TargetUrl = "/business-application" });
        audit.Stage(User, approve ? "BusinessApproved" : "BusinessRejected", kind == "company" ? "Company" : "ServiceCenter", id, "Verification decision saved.", before, new { IsApproved = approve, IsRejected = !approve });
        await db.SaveChangesAsync();
        var recipient = company?.User.Email ?? center?.User.Email;
        if (!string.IsNullOrWhiteSpace(recipient))
        {
            var message = approve ? "Your business account has been approved." : "Your business account was rejected. Reason: " + System.Net.WebUtility.HtmlEncode(reason);
            var sent = await email.SendAsync(recipient, "HOMEmind verification decision", message);
            if (!sent) TempData["VerificationNotice"] = "Decision saved, but email delivery failed.";
        }
        return RedirectToAction(nameof(Index));
    }
}
