using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Services;

public sealed class SmartWarrantyMonitoringService
{
    private readonly ApplicationDbContext _db;
    private readonly OllamaService _ai;
    private readonly NotificationService _notifications;
    private readonly ILogger<SmartWarrantyMonitoringService> _log;
    private readonly AISubscriptionService _subscriptions;
    // The smart alerts are a Premium feature (paid or free trial), so they are checked once per owner per run.
    private readonly Dictionary<string, bool> _hasPremium = new();

    public SmartWarrantyMonitoringService(ApplicationDbContext db, OllamaService ai, NotificationService notifications,
        AISubscriptionService subscriptions, ILogger<SmartWarrantyMonitoringService> log)
        => (_db, _ai, _notifications, _subscriptions, _log) = (db, ai, notifications, subscriptions, log);

    private async Task<bool> HasPremiumAsync(string ownerId)
    {
        if (_hasPremium.TryGetValue(ownerId, out var known)) return known;
        var status = await _subscriptions.GetStatusAsync(ownerId);
        return _hasPremium[ownerId] = status.HasAdvancedAccess;
    }

    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var devices = await _db.Devices
            .Include(d => d.Manufacturer).Include(d => d.Category)
            .Include(d => d.User).Include(d => d.Company)
            .Include(d => d.ServiceRequests).ThenInclude(r => r.ProblemReport)
            .AsSplitQuery().AsNoTracking()
            .Where(d => d.WarrantyEndDate.HasValue)
            .ToListAsync(cancellationToken);
        var sent = 0;
        foreach (var device in devices)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var days = (device.WarrantyEndDate!.Value.Date - today).Days;
            // Use the first due milestone when the app was offline for a few days.
            var milestone = days <= 0 ? "expired" : days <= 1 ? "1-day" : days <= 7 ? "7-days" : days <= 10 ? "10-days" : days <= 30 ? "30-days" : null;
            if (milestone == null || !IsValidWarrantyDate(device)) continue;
            var ownerKey = device.UserId != null ? "user:" + device.UserId : device.CompanyId != null ? "company:" + device.CompanyId : null;
            var ownerId = device.UserId ?? device.Company?.UserId;
            if (ownerKey == null || string.IsNullOrWhiteSpace(ownerId)) continue;
            if (!await HasPremiumAsync(ownerId)) continue;
            if (await _db.WarrantyAlerts.AnyAsync(a => a.DeviceId == device.DeviceId && a.Milestone == milestone && a.WarrantyDate == device.WarrantyEndDate.Value.Date && a.OwnerKey == ownerKey, cancellationToken)) continue;

            var facts = Facts(device, days);
            var title = days == 0 ? "Warranty expired" : $"Warranty expires in {days} day{(days == 1 ? "" : "s")}";
            var fallback = days == 0
                ? $"{facts.Name} warranty expired today. Review the device history and arrange service if it needs attention."
                : $"{facts.Name} warranty expires in {days} day{(days == 1 ? "" : "s")}. Complete any necessary warranty-covered maintenance before {facts.Warranty:dd MMM yyyy}.";
            var message = await ExplainAsync(facts, title, fallback, cancellationToken);
            var url = device.UserId != null ? $"/device-details/{device.DeviceId}" : "/company-equipment";
            await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
            if (await _db.WarrantyAlerts.AnyAsync(a => a.DeviceId == device.DeviceId && a.Milestone == milestone && a.WarrantyDate == device.WarrantyEndDate.Value.Date && a.OwnerKey == ownerKey, cancellationToken)) continue;
            _db.WarrantyAlerts.Add(new WarrantyAlert { DeviceId = device.DeviceId, OwnerKey = ownerKey, Milestone = milestone, WarrantyDate = device.WarrantyEndDate.Value.Date });
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // A second worker instance may have won the unique idempotency race.
                if (await AlertAlreadyExistsAsync(device.DeviceId, milestone, device.WarrantyEndDate.Value.Date, ownerKey, cancellationToken)) continue;
                throw;
            }
            await _notifications.CreateAsync(ownerId, "AI warranty reminder", message, url);
            sent++;
        }
        return sent + await RunInsightsAsync(cancellationToken);
    }

    // Maintenance reminders and repair-or-replace alerts (rules are in DeviceInsights).
    private async Task<int> RunInsightsAsync(CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var devices = await _db.Devices
            .Include(d => d.Manufacturer).Include(d => d.Company)
            .Include(d => d.ServiceRequests).ThenInclude(r => r.Invoice)
            .AsSplitQuery().AsNoTracking().ToListAsync(ct);
        var sent = 0;
        foreach (var device in devices)
        {
            ct.ThrowIfCancellationRequested();
            var ownerKey = device.UserId != null ? "user:" + device.UserId : device.CompanyId != null ? "company:" + device.CompanyId : null;
            var ownerId = device.UserId ?? device.Company?.UserId;
            if (ownerKey == null || string.IsNullOrWhiteSpace(ownerId)) continue;

            var insights = DeviceInsights.Evaluate(device, today).ToList();
            if (insights.Count == 0 || !await HasPremiumAsync(ownerId)) continue;

            foreach (var insight in insights)
            {
                if (await AlertAlreadyExistsAsync(device.DeviceId, insight.Milestone, insight.KeyDate, ownerKey, ct)) continue;
                _db.WarrantyAlerts.Add(new WarrantyAlert { DeviceId = device.DeviceId, OwnerKey = ownerKey, Milestone = insight.Milestone, WarrantyDate = insight.KeyDate });
                try { await _db.SaveChangesAsync(ct); }
                catch (DbUpdateException)
                {
                    // A second worker instance won the race; the other one sends it.
                    _db.ChangeTracker.Clear();
                    continue;
                }
                var message = await AdviceAsync(insight);
                var url = insight.Kind == "cost" ? $"/management/repair-replace?device={device.DeviceId}"
                    : device.UserId != null ? $"/device-details/{device.DeviceId}" : "/company-equipment";
                await _notifications.CreateAsync(ownerId, insight.Kind == "cost" ? "AI repair or replace alert" : "AI maintenance reminder", message, url);
                sent++;
            }
        }
        return sent;
    }

    private async Task<string> AdviceAsync(DeviceInsight insight)
    {
        var fallback = insight.Lead + " " + insight.Action;
        try
        {
            var prompt = "You are HOMEmind device monitoring. Use ONLY the verified facts below. Give one safe, practical next step in one or two sentences. Do not invent costs, dates, faults or prices. No greeting.\nFacts: " + insight.Lead;
            var advice = (await _ai.AskAsync(prompt, insight.Title)).Trim();
            return string.IsNullOrWhiteSpace(advice) || advice.Length > 600 ? fallback : insight.Lead + " " + advice;
        }
        catch (Exception ex) { _log.LogWarning(ex, "AI unavailable for {Title}; using verified fallback", insight.Title); return fallback; }
    }

    private async Task<string> ExplainAsync(DeviceFacts facts, string title, string fallback, CancellationToken ct)
    {
        try
        {
            var prompt = "You are HOMEmind warranty monitoring. Use ONLY the verified device facts below. Explain the reason for this alert and give one safe next action. Do not invent dates, costs, specifications, faults, or missing data. If history is insufficient, say so. Return one concise notification message, no greeting.\n" + facts.Text;
            var recommendation = (await _ai.AskAsync(prompt, title)).Trim();
            if (string.IsNullOrWhiteSpace(recommendation) || recommendation.Length > 800) return fallback;
            // Keep the date/count in a backend-computed sentence; AI supplies only the contextual recommendation.
            var verified = facts.Warranty.Date <= DateTime.UtcNow.Date
                ? $"{facts.Name} warranty expired on {facts.Warranty:dd MMM yyyy}."
                : $"{facts.Name} warranty expires on {facts.Warranty:dd MMM yyyy}.";
            return verified + " " + recommendation;
        }
        catch (Exception ex) { _log.LogWarning(ex, "AI unavailable for warranty alert; using verified fallback"); return fallback; }
    }

    private static DeviceFacts Facts(Device d, int days)
    {
        var completed = d.ServiceRequests.Where(r => r.RequestStatus == "Completed").ToList();
        var problems = completed.SelectMany(r => new[] { r.ProblemTitle, r.ProblemDescription, r.ProblemReport?.ProblemType, r.ProblemReport?.Details }).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        var repeated = problems.GroupBy(x => x!.Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => $"'{g.Key}' ({g.Count()} times)").ToList();
        var name = string.Join(" ", new[] { d.Manufacturer?.Name, d.Name }.Where(x => !string.IsNullOrWhiteSpace(x)));
        var text = $"Device: {name}. Model: {d.ModelNumber ?? "missing"}. Purchase date: {d.PurchaseDate?.ToString("yyyy-MM-dd") ?? "missing"}. Warranty end: {d.WarrantyEndDate:yyyy-MM-dd}. Days until end: {days}. Maintenance interval: {d.MaintenanceInterval ?? "missing"}. Last service: {d.LastServiceDate?.ToString("yyyy-MM-dd") ?? "missing"}. Completed repairs/services: {completed.Count}. Recorded problem details: {(problems.Count == 0 ? "none" : string.Join("; ", problems.Take(8)))}. Repeated identical recorded problems: {(repeated.Count == 0 ? "none detected" : string.Join("; ", repeated))}.";
        return new DeviceFacts(name, d.WarrantyEndDate!.Value, text);
    }
    private static bool IsValidWarrantyDate(Device device)
        => device.WarrantyEndDate is DateTime end && end.Year >= 2000 && (!device.PurchaseDate.HasValue || end.Date >= device.PurchaseDate.Value.Date);

    private Task<bool> AlertAlreadyExistsAsync(int deviceId, string milestone, DateTime warrantyDate, string ownerKey, CancellationToken ct)
        => _db.WarrantyAlerts.AnyAsync(a => a.DeviceId == deviceId && a.Milestone == milestone && a.WarrantyDate == warrantyDate && a.OwnerKey == ownerKey, ct);

    private sealed record DeviceFacts(string Name, DateTime Warranty, string Text);
}
