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
    [HttpGet("company-requests")]
    public async Task<IActionResult> Requests()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var requests = await Db.ServiceRequests.AsNoTracking()
            .Where(r => r.Device.Company != null && r.Device.Company.UserId == id && r.UserId == id)
            .Include(r => r.Device).ThenInclude(d => d.CompanyLocation)
            .Include(r => r.Technician).ThenInclude(t => t!.User)
            .Include(r => r.ServiceCenter).Include(r => r.Invoice).Include(r => r.Payment)
            .Include(r => r.WarrantyClaim).Include(r => r.StatusHistory)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();
        return View(requests);
    }
}
