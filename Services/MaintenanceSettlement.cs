using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Services;

public static class MaintenanceSettlement
{
    // The caller owns the invoice lock and transaction, and persists the verified payment in it.
    public static async Task CloseAsync(ApplicationDbContext db, int id, DateTime now)
    {
        var changed = await db.ServiceRequests.Where(r => r.ServiceRequestId == id && r.RequestStatus == "AwaitingPayment" &&
            (r.Invoice == null || r.Invoice.CustomerSignedAt == null || r.Invoice.TechnicianSignedAt != null))
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RequestStatus, "Completed").SetProperty(r => r.CompletedAt, (DateTime?)now));
        if (changed == 0) return;
        db.RequestStatusHistories.Add(new RequestStatusHistory { ServiceRequestId = id, Status = "Completed", ChangedAt = now, Notes = "Payment confirmed. Service request closed." });
        var owner = await db.ServiceRequests.Where(r => r.ServiceRequestId == id)
            .Select(r => new { r.UserId, r.Device.CompanyId }).SingleAsync();
        db.Notifications.Add(new Notification { UserId = owner.UserId, Title = "Payment confirmed", Message = "Payment confirmed and request HM-" + id + " closed.", TargetUrl = owner.CompanyId.HasValue ? "/company-invoice-payment?id=" + id : "/payment-receipt?id=" + id });
    }
}
