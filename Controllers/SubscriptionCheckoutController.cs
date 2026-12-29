using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
namespace HomeMindOrange1.Controllers;

[Authorize(Roles = "Individual,CompanyAdmin,Technician,ServiceCenter")]
[Route("subscription-checkout")]
[AutoValidateAntiforgeryToken]
public class SubscriptionCheckoutController(ApplicationDbContext db, UserManager<ApplicationUser> users, PayPalService paypal, IEmailService email, ILogger<SubscriptionCheckoutController> log) : Controller
{
    // A paid subscription can be renewed only during its last days, so an active plan cannot be paid for again by mistake.
    private const int RenewalWindowDays = 7;

    [HttpGet("")]
    public async Task<IActionResult> Index(string? kind)
    {
        var uid = users.GetUserId(User)!;
        var provider = kind == "Provider";
        ViewBag.Key = Guid.NewGuid();
        ViewBag.Configured = paypal.IsConfigured;
        ViewBag.Rate = paypal.JodToUsd;
        ViewBag.Kind = provider ? "Provider" : "AI";
        var paidUntil = await PaidUntilAsync(uid, provider ? "Provider" : "AI");
        ViewBag.PaidUntil = paidUntil;
        ViewBag.CanPay = !(paidUntil is DateTime until && until > DateTime.UtcNow.AddDays(RenewalWindowDays));
        if (provider)
        {
            var plan = await GetProviderPlanAsync(uid);
            if (plan == null) return NotFound();
            ViewBag.PlanPrice = plan.MonthlyPrice;
            ViewBag.PlanName = plan.Name;
        }
        else
        {
            var plan = await db.AIPlans.AsNoTracking().SingleAsync(x => x.IsPremium);
            ViewBag.PlanPrice = plan.MonthlyPrice;
            ViewBag.PlanName = "HOMEmind AI Premium";
        }
        return View(await db.SubscriptionTransactions.AsNoTracking().Where(x => x.UserId == uid && x.Kind == (provider ? "Provider" : "AI")).OrderByDescending(x => x.CreatedAt).Take(20).ToListAsync());
    }

    [HttpPost("start")]
    public async Task<IActionResult> Start(Guid key, string kind)
    {
        if (key == Guid.Empty || (kind != "AI" && kind != "Provider")) return BadRequest();
        if (!paypal.IsConfigured) { TempData["PaymentNotice"] = "PayPal is not configured yet."; return RedirectToAction(nameof(Index), new { kind }); }
        var uid = users.GetUserId(User)!;
        await using var creation = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM dbo.AspNetUsers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {uid}");
        var existing = await db.SubscriptionTransactions.FindAsync(key);
        if (existing != null) return existing.UserId == uid ? RedirectToAction(nameof(Index), new { kind }) : Forbid();

        if (await db.SubscriptionTransactions.AnyAsync(t => t.UserId == uid && t.Kind == kind && (t.State == "Created" || t.State == "Capturing")))
        {
            TempData["PaymentNotice"] = "Verify or cancel the existing payment attempt before starting another.";
            return RedirectToAction(nameof(Index), new { kind });
        }
        // Already paid and not close to the end: do not take another payment.
        var activeUntil = await PaidUntilAsync(uid, kind);
        if (activeUntil is DateTime paidTo && paidTo > DateTime.UtcNow.AddDays(RenewalWindowDays))
        {
            TempData["PaymentNotice"] = $"Your subscription is already active until {paidTo:dd MMM yyyy} (UTC). You can renew during the last {RenewalWindowDays} days. You were not charged.";
            return RedirectToAction(nameof(Index), new { kind });
        }

        decimal amount;
        int targetId;
        if (kind == "Provider")
        {
            var plan = await GetProviderPlanAsync(uid);
            if (plan == null || plan.MonthlyPrice <= 0) return BadRequest();
            amount = plan.MonthlyPrice;
            targetId = plan.ProviderPlanId;
        }
        else
        {
            var plan = await db.AIPlans.AsNoTracking().SingleOrDefaultAsync(x => x.IsPremium);
            if (plan == null || plan.MonthlyPrice <= 0) return BadRequest();
            amount = plan.MonthlyPrice;
            targetId = plan.AIPlanId;
        }
        var now = DateTime.UtcNow;
        var row = new SubscriptionTransaction { Id = key, UserId = uid, Kind = kind, TargetId = targetId, Amount = amount, AmountUsd = paypal.ToUsd(amount), CreatedAt = now, State = "Created",
            SecurityAlert = await db.SubscriptionTransactions.CountAsync(x => x.UserId == uid && x.CreatedAt >= now.AddSeconds(-30)) >= 2 };
        db.SubscriptionTransactions.Add(row);
        await db.SaveChangesAsync();
        await creation.CommitAsync();
        try
        {
            var description = kind == "Provider" ? "HOMEmind provider subscription (1 month)" : "HOMEmind AI Premium (1 month)";
            var order = await paypal.CreateOrderAsync((row.AmountUsd ?? paypal.ToUsd(row.Amount)), key.ToString("N"), description,
                Url.Action(nameof(Return), null, new { kind }, Request.Scheme)!, Url.Action(nameof(Cancel), null, new { key, kind }, Request.Scheme)!);
            row.MessageId = order.Id;
            await db.SaveChangesAsync();
            return Redirect(order.ApproveUrl);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "PayPal order creation failed");
            row.State = "Failed"; await db.SaveChangesAsync();
            TempData["PaymentNotice"] = "Could not reach PayPal. No payment was taken.";
            return RedirectToAction(nameof(Index), new { kind });
        }
    }

    // PayPal sends the buyer back here with ?token=<orderId> after approval (wallet flow).
    [HttpGet("return")]
    public async Task<IActionResult> Return(string token, string? kind)
    {
        var (ok, message) = await CompleteAsync(token, users.GetUserId(User)!);
        TempData["PaymentNotice"] = message;
        var home = kind == "Provider"
            ? (User.IsInRole("CompanyAdmin") ? "/company-subscription" : "/provider-plans")
            : User.IsInRole("CompanyAdmin") ? "/company-ai-assistant" : User.IsInRole("Individual") ? "/ai-assistant" : "/provider-ai-assistant";
        return ok ? Redirect(home) : RedirectToAction(nameof(Index), new { kind });
    }

    // Captures the order, verifies it, then activates AI Premium once (safe to call twice).
    private async Task<(bool ok, string message)> CompleteAsync(string orderId, string uid, PayPalService.Capture? capturedResult = null)
    {
        var row = await db.SubscriptionTransactions.FirstOrDefaultAsync(x => x.MessageId == orderId && x.UserId == uid);
        if (row == null) return (false, "Payment not found.");
        if (row.State == "Completed") return (true, "This payment was already completed.");
        if (row.State is not ("Created" or "Capturing")) return (false, "This payment can no longer be completed.");
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM dbo.AspNetUsers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {uid}");
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM dbo.SubscriptionTransactions WITH (UPDLOCK, HOLDLOCK) WHERE Id = {row.Id}");
            await db.Entry(row).ReloadAsync();
            if (row.State == "Completed") return (true, "This payment was already completed.");
            if (row.State is not ("Created" or "Capturing")) return (false, "Payment is closed.");
            var providerAccount = row.Kind == "Provider" ? await GetProviderSubscriptionAsync(uid, row.TargetId) : null;
            if (row.Kind == "Provider" && providerAccount == null) return (false, "Provider subscription not found.");
            if (providerAccount != null)
            {
                await db.Entry(providerAccount).ReloadAsync();
                await db.Entry(providerAccount.Plan).ReloadAsync();
            }
            var order = await paypal.GetOrderAsync(orderId);
            if (order.CustomId != row.Id.ToString("N") || order.Currency != "USD" || order.Value != (row.AmountUsd ?? paypal.ToUsd(row.Amount)))
                return (false, "PayPal order could not be verified.");
            var cap = capturedResult ?? order.Capture;
            if (cap?.Completed != true)
            {
                if (providerAccount != null && (!providerAccount.IsActive || !providerAccount.Plan.IsActive))
                    return (false, "Subscription is suspended. Contact support before paying.");
                if (order.Status != "APPROVED" || order.HasCaptures) return (false, "PayPal approval or settlement is pending.");
                row.State = "Capturing";
                await db.SaveChangesAsync(); await tx.CommitAsync();
                var captured = await paypal.CaptureOrderAsync(orderId);
                if (!captured.Completed) return (false, "PayPal settlement is pending. Verify this payment later.");
                return await CompleteAsync(orderId, uid, captured);
            }
            var expected = (row.AmountUsd ?? paypal.ToUsd(row.Amount));
            if (!cap.Completed || cap.CustomId != row.Id.ToString("N") || cap.Currency != "USD" || Math.Abs(cap.Value - expected) > 0.02m)
            {
                return (false, "Payment could not be verified. Contact support before paying again.");
            }
            var fresh = row;
            if (fresh!.State != "Completed")
            {
                var now = DateTime.UtcNow;
                if (fresh.Kind == "Provider")
                {
                    var subscription = await GetProviderSubscriptionAsync(uid, fresh.TargetId);
                    if (subscription == null) return (false, "Provider subscription not found.");
                    subscription.PaidUntil = (subscription.PaidUntil is DateTime p && p > now ? p : now).AddMonths(1);
                    // Preserve an administrative suspension even when reconciling an earlier charge.
                    db.SubscriptionPayments.Add(new SubscriptionPayment { ProviderSubscriptionId = subscription.ProviderSubscriptionId, Amount = fresh.Amount, PaymentMethod = "PayPal", PaymentStatus = "Paid", PaidAt = now });
                }
                else
                {
                    var plan = await db.AIPlans.SingleAsync(x => x.IsPremium);
                    var sub = await db.AISubscriptions.SingleOrDefaultAsync(x => x.UserId == uid);
                    if (sub == null) { sub = new AISubscription { UserId = uid, AIPlanId = plan.AIPlanId, StartDate = now, TrialEndDate = now }; db.AISubscriptions.Add(sub); }
                    sub.AIPlanId = plan.AIPlanId;
                    sub.PaidUntil = (sub.PaidUntil is DateTime p && p > now ? p : now).AddMonths(1);
                }
                fresh.State = "Completed";
                await db.SaveChangesAsync(); await tx.CommitAsync();
                await SendReceiptEmailAsync(uid, fresh); // a failed email never affects the payment
            }
            return (true, row.Kind == "Provider" ? "Payment received. Your provider subscription is active." : "Payment received. AI Premium is active.");
        }
        catch (Exception ex)
        {
            log.LogError(ex, "PayPal capture failed for {Order}", orderId);
            return (false, "We could not confirm the payment. If PayPal charged you, contact support with the reference.");
        }
    }

    [HttpPost("verify")]
    public async Task<IActionResult> Verify(Guid id)
    {
        var uid = users.GetUserId(User)!;
        var row = await db.SubscriptionTransactions.AsNoTracking().SingleOrDefaultAsync(t => t.Id == id && t.UserId == uid);
        if (row == null) return NotFound();
        if (row.MessageId == null) TempData["PaymentNotice"] = "Order creation was not completed. Cancel this attempt before starting again.";
        else
        {
            var result = await CompleteAsync(row.MessageId, uid);
            TempData["PaymentNotice"] = result.message;
        }
        return RedirectToAction(nameof(Index), new { kind = row.Kind });
    }

    // The receipt of one completed payment. Only its owner can open it.
    [HttpGet("receipt/{id:guid}")]
    public async Task<IActionResult> Receipt(Guid id)
    {
        var uid = users.GetUserId(User)!;
        var payment = await db.SubscriptionTransactions.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid && x.State == "Completed");
        if (payment == null) return NotFound();
        var user = await users.FindByIdAsync(uid);
        var plan = payment.Kind == "Provider"
            ? (await db.ProviderPlans.AsNoTracking().FirstOrDefaultAsync(p => p.ProviderPlanId == payment.TargetId))?.Name ?? "HOMEmind subscription"
            : "HOMEmind AI Premium";
        return View(new HomeMindOrange1.ViewModels.SubscriptionReceiptViewModel(
            payment, plan, user?.FullName ?? "", user?.Email ?? "", (payment.AmountUsd ?? paypal.ToUsd(payment.Amount))));
    }

    private async Task SendReceiptEmailAsync(string uid, SubscriptionTransaction payment)
    {
        try
        {
            var user = await users.FindByIdAsync(uid);
            if (string.IsNullOrWhiteSpace(user?.Email)) return;
            var link = Url.Action(nameof(Receipt), null, new { id = payment.Id }, Request.Scheme);
            var name = System.Net.WebUtility.HtmlEncode(user.FullName);
            var body = $"<p>Hello {name},</p><p>Thank you. We received your payment of <b>{payment.Amount:0.00} JOD</b> " +
                       $"(charged as {(payment.AmountUsd ?? paypal.ToUsd(payment.Amount)):0.00} USD through PayPal).</p>" +
                       $"<p>Your receipt: <a href=\"{link}\">view receipt</a></p>";
            await email.SendAsync(user.Email, "Your HOMEmind payment receipt", body);
        }
        catch (Exception ex) { log.LogWarning(ex, "Could not send the receipt email for {Payment}", payment.Id); }
    }

    [HttpGet("cancel")]
    public async Task<IActionResult> Cancel(Guid key, string? kind)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM dbo.SubscriptionTransactions WITH (UPDLOCK, HOLDLOCK) WHERE Id = {key}");
        var row = await db.SubscriptionTransactions.SingleOrDefaultAsync(x => x.Id == key && x.UserId == users.GetUserId(User));
        if (row != null && row.State is "Created" or "Capturing")
        {
            if (row.MessageId != null)
            {
                try
                {
                    var order = await paypal.GetOrderAsync(row.MessageId);
                    if (order.HasCaptures || row.State == "Capturing")
                    {
                        TempData["PaymentNotice"] = "Payment requires verification. Resume the PayPal return; do not pay again.";
                        return RedirectToAction(nameof(Index), new { kind });
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException)
                {
                    TempData["PaymentNotice"] = "Cancellation could not be verified. Try again before starting another payment.";
                    return RedirectToAction(nameof(Index), new { kind });
                }
            }
            row.State = "Cancelled"; await db.SaveChangesAsync(); await tx.CommitAsync();
        }
        TempData["PaymentNotice"] = "Payment cancelled. You were not charged.";
        return RedirectToAction(nameof(Index), new { kind });
    }

    private async Task<ProviderPlan?> GetProviderPlanAsync(string userId)
    {
        var subscription = await GetProviderSubscriptionAsync(userId);
        return subscription?.IsActive == true && subscription.Plan.IsActive ? subscription.Plan : null;
    }

    private Task<ProviderSubscription?> GetProviderSubscriptionAsync(string userId, int? planId = null)
    {
        string type;
        if (User.IsInRole("Technician")) type = "Technician";
        else if (User.IsInRole("ServiceCenter")) type = "ServiceCenter";
        else if (User.IsInRole("CompanyAdmin")) type = "Company";
        else return Task.FromResult<ProviderSubscription?>(null);
        return db.ProviderSubscriptions.Include(s => s.Plan)
            .Where(s => s.Plan.ProviderType == type && (!planId.HasValue || s.ProviderPlanId == planId) && (
                type == "Technician" ? s.Technician != null && s.Technician.UserId == userId
                : type == "ServiceCenter" ? s.ServiceCenter != null && s.ServiceCenter.UserId == userId
                : s.Company != null && s.Company.UserId == userId))
            .OrderByDescending(s => s.StartDate)
            .FirstOrDefaultAsync();
    }

    // The date the paid period ends (null when nothing was ever paid).
    private async Task<DateTime?> PaidUntilAsync(string userId, string kind)
    {
        if (kind == "Provider") return (await GetProviderSubscriptionAsync(userId))?.PaidUntil;
        return (await db.AISubscriptions.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId))?.PaidUntil;
    }
}
