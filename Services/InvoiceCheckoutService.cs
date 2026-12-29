using System.Data;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Services;

public sealed class InvoiceCheckoutService(ApplicationDbContext db, PayPalService paypal)
{
    public sealed record Result(bool Success, string Message, string? Redirect = null);
    public Task<InvoicePaymentAttempt?> OpenAsync(int id, string uid) => db.InvoicePaymentAttempts.AsNoTracking()
        .SingleOrDefaultAsync(a => a.ServiceRequestId == id && a.UserId == uid && a.IsOpen);

    private IQueryable<ServiceInvoice> Owned(int id, string uid, bool company) => db.ServiceInvoices.Where(i =>
        i.ServiceRequestId == id && i.ServiceRequest.UserId == uid && (i.ServiceRequest.RequestStatus == "AwaitingPayment" || i.ServiceRequest.RequestStatus == "Completed") &&
        i.ServiceRequest.Technician != null && i.ServiceRequest.Technician.TechnicianType == "Independent" &&
        (company ? i.ServiceRequest.Device.Company != null && i.ServiceRequest.Device.Company.UserId == uid
                 : i.ServiceRequest.Device.UserId == uid && i.ServiceRequest.Device.CompanyId == null));

    private Task LockAsync(int id) => db.Database.ExecuteSqlInterpolatedAsync(
        $"SELECT ServiceInvoiceId FROM dbo.ServiceInvoices WITH (UPDLOCK, HOLDLOCK) WHERE ServiceRequestId = {id}");

    public async Task<Result> StartAsync(int id, string uid, bool company, string returnUrl, string cancelUrl, string? signature = null)
    {
        if (!paypal.IsConfigured) return new(false, "PayPal is not configured yet.");
        InvoicePaymentAttempt attempt;
        await using (var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable))
        {
            await LockAsync(id);
            var invoice = await Owned(id, uid, company).SingleOrDefaultAsync();
            if (invoice == null || invoice.Status != "PendingApproval" || await db.Payments.AnyAsync(p => p.ServiceRequestId == id))
                return new(false, "Invoice already processed or unavailable.");
            if (invoice.CustomerSignedAt == null)
            {
                if (!ValidSignature(signature)) return new(false, "Enter your signature before proceeding.");
                invoice.CustomerSignature = signature!.Trim(); invoice.CustomerSignedAt = DateTime.UtcNow;
            }
            if (invoice.TotalAmount <= 0) return new(false, "Use cash confirmation for a zero-total invoice.");
            attempt = await db.InvoicePaymentAttempts.SingleOrDefaultAsync(a => a.ServiceRequestId == id && a.IsOpen)
                ?? new InvoicePaymentAttempt { Id = Guid.NewGuid(), ServiceRequestId = id, UserId = uid, AmountJod = invoice.TotalAmount, AmountUsd = paypal.ToUsd(invoice.TotalAmount) };
            if (attempt.UserId != uid || attempt.AmountJod != invoice.TotalAmount) return new(false, "Payment details changed. Contact support.");
            if (attempt.OrderId != null && attempt.ApproveUrl != null)
            {
                await db.SaveChangesAsync(); await tx.CommitAsync();
                return new(true, "Resume the existing PayPal order.", attempt.ApproveUrl);
            }
            if (db.Entry(attempt).State == EntityState.Detached) db.InvoicePaymentAttempts.Add(attempt);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        // A crash here leaves a durable Creating attempt. Reusing its Id recovers the same order.
        var order = await paypal.CreateOrderAsync(attempt.AmountUsd, "invoice-attempt:" + attempt.Id.ToString("N"),
            "HOMEmind invoice HM-" + id, returnUrl, cancelUrl);
        await using var attach = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(id);
        await db.Entry(attempt).ReloadAsync();
        if (!attempt.IsOpen) return new(false, "This payment attempt was cancelled. Start again if needed.");
        attempt.OrderId = order.Id; attempt.ApproveUrl = order.ApproveUrl; attempt.State = "Created";
        await db.SaveChangesAsync(); await attach.CommitAsync();
        return new(true, "Continue to PayPal.", order.ApproveUrl);
    }

    public static bool ValidSignature(string? signature) => !string.IsNullOrWhiteSpace(signature) && signature.Trim().Length is >= 2 and <= 160;

    public async Task<Result> CashAsync(int id, string uid, bool company, string? signature = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(id);
        var invoice = await Owned(id, uid, company).SingleOrDefaultAsync();
        if (invoice == null || invoice.Status != "PendingApproval" || await db.Payments.AnyAsync(p => p.ServiceRequestId == id))
            return new(false, "Invoice already processed or unavailable.");
        if (await db.InvoicePaymentAttempts.AnyAsync(a => a.ServiceRequestId == id && a.IsOpen))
            return new(false, "Verify or cancel the existing PayPal attempt before reporting cash.");
        if (invoice.CustomerSignedAt == null)
        {
            if (!ValidSignature(signature)) return new(false, "Enter your signature before proceeding.");
            invoice.CustomerSignature = signature!.Trim(); invoice.CustomerSignedAt = DateTime.UtcNow;
        }
        invoice.Status = "Approved"; invoice.ApprovedAt = DateTime.UtcNow;
        db.Payments.Add(new Payment { ServiceRequestId = id, Amount = invoice.TotalAmount, PaymentMethod = "Cash", PaymentStatus = "Pending" });
        var technician = await db.ServiceRequests.Where(r => r.ServiceRequestId == id).Select(r => r.Technician!.UserId).SingleAsync();
        if (!string.IsNullOrEmpty(technician)) db.Notifications.Add(new Notification { UserId = technician, Title = "Confirm cash payment", Message = "Customer reported cash payment for HM-" + id + ". Confirm only after receiving it.", TargetUrl = "/technician-earnings" });
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return new(true, "Cash reported. Awaiting technician confirmation.");
    }

    public Task<Result> CompleteAsync(int id, string uid, bool company, string orderId, bool cancel = false) =>
        CompleteCoreAsync(id, uid, company, orderId, cancel, null);

    private async Task<Result> CompleteCoreAsync(int id, string uid, bool company, string orderId, bool cancel, PayPalService.Capture? capturedResult)
    {
        // A durable Capturing state survives process/SQL failure while the external request runs.
        // Cash/cancel cannot release an uncertain capture. All callbacks share the invoice lock.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(id);
        var invoice = await Owned(id, uid, company).SingleOrDefaultAsync();
        var attempt = await db.InvoicePaymentAttempts.SingleOrDefaultAsync(a => a.ServiceRequestId == id && a.UserId == uid && a.OrderId == orderId);
        if (invoice == null || attempt == null || string.IsNullOrWhiteSpace(orderId)) return new(false, "Payment not found.");
        await db.Entry(invoice).ReloadAsync(); await db.Entry(attempt).ReloadAsync();
        if (attempt.State == "Completed") return new(true, "Payment already confirmed.");
        if (!attempt.IsOpen) return new(false, "Payment attempt is closed.");
        if (invoice.Status != "PendingApproval" || invoice.TotalAmount != attempt.AmountJod || await db.Payments.AnyAsync(p => p.ServiceRequestId == id))
            return new(false, "Invoice already processed. Contact support with your payment reference.");
        var order = await paypal.GetOrderAsync(orderId);
        if (order.CustomId != "invoice-attempt:" + attempt.Id.ToString("N") || order.Currency != "USD" || order.Value != attempt.AmountUsd)
            return new(false, "PayPal order could not be verified.");
        var capture = capturedResult ?? order.Capture;
        if (cancel && capture?.Completed != true)
        {
            // Pending/unknown captures must be reconciled, never released for cash.
            if (order.HasCaptures || attempt.State == "Capturing") return new(false, "PayPal is processing or reconciling this payment. Verify it again later.");
            attempt.State = "Cancelled"; attempt.IsOpen = false;
            await db.SaveChangesAsync(); await tx.CommitAsync();
            return new(true, "PayPal attempt cancelled. You may choose another payment method.");
        }
        if (capture?.Completed != true)
        {
            if (order.Status != "APPROVED" || order.HasCaptures) return new(false, "PayPal approval or settlement is still pending.");
            attempt.State = "Capturing";
            await db.SaveChangesAsync(); await tx.CommitAsync();
            // This state must commit before sending a charge. Retries use the same stored order
            // and PayPal idempotency key; an unknown outcome never enables another payment.
            var captured = await paypal.CaptureOrderAsync(orderId);
            if (!captured.Completed) return new(false, "PayPal settlement is pending. Verify the existing attempt later.");
            return await CompleteCoreAsync(id, uid, company, orderId, false, captured);
        }
        if (!capture.Completed || string.IsNullOrWhiteSpace(capture.CaptureId) || capture.CustomId != order.CustomId || capture.Currency != "USD" || capture.Value != attempt.AmountUsd)
            return new(false, "Payment outcome is unresolved. Verify this attempt again; do not pay again.");
        invoice.Status = "Approved"; invoice.ApprovedAt = DateTime.UtcNow;
        db.Payments.Add(new Payment { ServiceRequestId = id, Amount = attempt.AmountJod, PaymentMethod = "PayPal", PaymentStatus = "Paid", PaidAt = DateTime.UtcNow });
        if (invoice.CustomerSignedAt.HasValue)
        {
            var technician = await db.ServiceRequests.Where(r => r.ServiceRequestId == id).Select(r => r.Technician!.UserId).SingleAsync();
            db.Notifications.Add(new Notification { UserId = technician, Title = "Invoice ready for signature", Message = "PayPal payment verified for HM-" + id + ". Sign the final invoice.", TargetUrl = "/technician-earnings" });
        }
        else await MaintenanceSettlement.CloseAsync(db, id, DateTime.UtcNow);
        attempt.CaptureId = capture.CaptureId; attempt.State = "Completed"; attempt.IsOpen = false; attempt.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return new(true, invoice.CustomerSignedAt.HasValue ? "Payment verified. Awaiting technician signature." : "PayPal payment confirmed.");
    }

    public async Task<Result> CancelUncreatedAsync(int id, string uid, bool company)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(id);
        if (!await Owned(id, uid, company).AnyAsync()) return new(false, "Invoice unavailable.");
        var attempt = await db.InvoicePaymentAttempts.SingleOrDefaultAsync(a => a.ServiceRequestId == id && a.UserId == uid && a.IsOpen);
        if (attempt == null) return new(true, "No open payment attempt.");
        if (attempt.OrderId != null) return new(false, "Verify the existing order before cancelling.");
        // No capture endpoint can use an order that has not been attached. A late create checks IsOpen.
        attempt.State = "Cancelled"; attempt.IsOpen = false;
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return new(true, "PayPal attempt cancelled.");
    }
}
