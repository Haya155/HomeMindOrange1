using HomeMindOrange1.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace HomeMindOrange1.Services;

public static class PrivateUploadAccess
{
    public static async Task<bool> AllowedAsync(HttpContext http)
    {
        var uid = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (uid == null) return false;
        if (http.User.IsInRole("Admin")) return true;
        var path = http.Request.Path.Value!;
        var db = http.RequestServices.GetRequiredService<ApplicationDbContext>();
        if (path.StartsWith("/uploads/devices/", StringComparison.OrdinalIgnoreCase))
            return await db.Devices.AnyAsync(d => (d.ImagePath == path || d.PurchaseProofPath == path) &&
                (d.UserId == uid || (d.Company != null && d.Company.UserId == uid) ||
                 d.ServiceRequests.Any(r => (r.Technician != null && r.Technician.UserId == uid) || (r.ServiceCenter != null && r.ServiceCenter.UserId == uid))), http.RequestAborted);
        if (path.StartsWith("/uploads/service-requests/", StringComparison.OrdinalIgnoreCase))
            return await db.ServiceRequests.AnyAsync(r => r.ProblemPhotoPath == path && (r.UserId == uid ||
                (r.Technician != null && r.Technician.UserId == uid) || (r.ServiceCenter != null && r.ServiceCenter.UserId == uid)), http.RequestAborted);
        return await db.ServiceProblemReports.AnyAsync(p => p.PhotoPath == path && (p.ServiceRequest.UserId == uid ||
            (p.ServiceRequest.Technician != null && p.ServiceRequest.Technician.UserId == uid) ||
            (p.ServiceRequest.ServiceCenter != null && p.ServiceRequest.ServiceCenter.UserId == uid)), http.RequestAborted);
    }
}
