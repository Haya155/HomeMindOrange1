using HomeMindOrange1.Data;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HomeMindOrange1.Controllers;

[Authorize(Roles = "Individual,CompanyAdmin,Technician")]
public class ServiceInvoiceDocumentController(ApplicationDbContext db, IWebHostEnvironment environment) : Controller
{
    [HttpGet("service-invoice/{id:int}.pdf")]
    [HttpGet("service-invoice/{id:int}/receipt.pdf")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Download(int id)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var individual = User.IsInRole("Individual");
        var company = User.IsInRole("CompanyAdmin");
        var technician = User.IsInRole("Technician");
        var request = await db.ServiceRequests.AsNoTracking()
            .Include(r => r.Invoice).ThenInclude(i => i!.Items).Include(r => r.Payment)
            .Include(r => r.User).Include(r => r.Device).ThenInclude(d => d.Manufacturer)
            .Include(r => r.Technician).ThenInclude(t => t!.User).Include(r => r.ServiceCenter)
            .SingleOrDefaultAsync(r => r.ServiceRequestId == id && (
                (individual && r.UserId == uid && r.Device.UserId == uid && r.Device.CompanyId == null) ||
                (company && r.UserId == uid && r.Device.Company != null && r.Device.Company.UserId == uid) ||
                (technician && r.Technician != null && r.Technician.UserId == uid && r.Technician.IsApproved && !r.Technician.IsRejected)));
        var receipt = Request.Path.Value?.EndsWith("/receipt.pdf", StringComparison.OrdinalIgnoreCase) == true;
        if (request?.Invoice == null || (receipt && (request.Payment?.PaymentStatus != "Paid" || (request.Invoice.CustomerSignedAt.HasValue && request.RequestStatus != "Completed")))) return NotFound();
        return File(ServiceInvoicePdf.Generate(request, environment, receipt), "application/pdf",
            $"HOMEmind-{(receipt ? "Receipt" : "Invoice")}-{request.Invoice.ServiceInvoiceId}.pdf");
    }
}
