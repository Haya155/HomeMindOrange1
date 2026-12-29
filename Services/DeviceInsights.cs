using HomeMindOrange1.Models;

namespace HomeMindOrange1.Services;

public record DeviceInsight(string Kind, string Milestone, DateTime KeyDate, string Title, string Lead, string Action);
public record InsightRow(string Kind, string Device, string Text, string Url);
public record DeviceInsightsSummary(int WarrantySoon, int MaintenanceDue, int CostAlerts, IReadOnlyList<InsightRow> Rows);

/// <summary>
/// The rules behind the AI alerts. The background worker sends them as notifications and the AI page counts them,
/// so both always agree. Needs ServiceRequests and their Invoice loaded on the device.
/// </summary>
public static class DeviceInsights
{
    public const int MaintenanceMonths = 12;
    public const int WarrantyWindowDays = 30;

    public static string NameOf(Device d) =>
        string.IsNullOrWhiteSpace(d.Manufacturer?.Name) || (d.Name ?? "").StartsWith(d.Manufacturer.Name + " ", StringComparison.OrdinalIgnoreCase) ? d.Name ?? "Device" : $"{d.Manufacturer.Name} {d.Name}";

    public static IEnumerable<DeviceInsight> Evaluate(Device d, DateTime today)
    {
        var name = NameOf(d);
        var completed = d.ServiceRequests.Where(r => r.RequestStatus == "Completed").ToList();

        // 1) No maintenance for a long time (counted from the last service, or from the purchase).
        DateTime? last = d.LastServiceDate;
        foreach (var r in completed.Where(r => d.CompanyId == null || r.ServiceType == "Maintenance"))
        {
            var when = r.CompletedAt ?? r.CreatedAt;
            if (last == null || when > last) last = when;
        }
        var since = last ?? d.PurchaseDate;
        var interval = d.MaintenanceInterval switch { "Every month" => 1, "Every 3 months" => 3, "Every 6 months" => 6, "Every year" => 12, "No schedule" => 0, _ => MaintenanceMonths };
        var lead = d.ReminderLead switch { "1 week" => 7, "2 weeks" => 14, "1 month" => 30, _ => 0 };
        if (interval > 0 && since.HasValue && since.Value.Date.AddMonths(interval).AddDays(-lead) <= today.Date)
        {
            var due = since.Value.Date.AddMonths(interval);
            var days = (today.Date - due).Days;
            var status = days > 0 ? $"Maintenance overdue by {days} days" : days == 0 ? "Maintenance due today" : $"Maintenance due in {-days} days";
            var from = last.HasValue ? $"last service: {last.Value:dd MMM yyyy}" : $"no service recorded since purchase on {since.Value:dd MMM yyyy}";
            yield return new DeviceInsight("maintenance", "maintenance-" + interval + "m", since.Value.Date.AddMonths(interval), "Maintenance reminder",
                $"{status}. Scheduled date: {due:dd MMM yyyy} ({from}).",
                "Book a maintenance visit to keep it running safely and to protect any remaining warranty.");
        }

        // 2) Repairs that cost a large part of the price (or more than the price).
        var repairs = completed.Where(r => string.Equals(r.ServiceType, "Repair", StringComparison.OrdinalIgnoreCase)).ToList();
        var spent = repairs.Sum(r => r.Invoice?.TotalAmount ?? 0m);
        if (d.PurchasePrice is > 0 && spent > 0)
        {
            var ratio = spent / d.PurchasePrice.Value;
            var key = repairs.Max(r => r.CompletedAt ?? r.CreatedAt).Date; // a new alert only after another repair
            if (ratio >= 1m)
                yield return new DeviceInsight("cost", "cost-over-price", key, "Repair or replace alert",
                    $"Repairs on {name} have cost {spent:0.##} JOD, more than you paid for it ({d.PurchasePrice.Value:0.##} JOD).",
                    "Another repair is rarely worth it. Compare the next repair quote with the cost of a new unit.");
            else if (ratio >= 0.5m)
                yield return new DeviceInsight("cost", "cost-50pct", key, "Repair or replace alert",
                    $"Repairs on {name} have cost {spent:0.##} JOD, which is {ratio:P0} of its purchase price ({d.PurchasePrice.Value:0.##} JOD).",
                    "Before the next repair, compare the quote with the price of a new unit before deciding.");
        }
    }

    public static DeviceInsightsSummary Summarize(IEnumerable<Device> devices, DateTime today, bool individual)
    {
        int warranty = 0, maintenance = 0, cost = 0;
        var rows = new List<InsightRow>();
        foreach (var d in devices)
        {
            var name = NameOf(d);
            var deviceUrl = individual ? $"/device-details/{d.DeviceId}" : "/company-equipment";
            if (d.WarrantyEndDate is DateTime end && end.Year >= 2000)
            {
                var days = (end.Date - today.Date).Days;
                if (days >= 0 && days <= WarrantyWindowDays)
                {
                    warranty++;
                    rows.Add(new InsightRow("warranty", name, days == 0 ? "Warranty ends today. Check any existing issues before coverage expires." : $"Warranty ends in {days} day{(days == 1 ? "" : "s")}", deviceUrl));
                }
            }
            foreach (var insight in Evaluate(d, today))
            {
                if (insight.Kind == "maintenance")
                {
                    maintenance++;
                    rows.Add(new InsightRow("maintenance", name, insight.Lead, deviceUrl));
                }
                else
                {
                    cost++;
                    rows.Add(new InsightRow("cost", name, insight.Milestone == "cost-over-price" ? "Repairs cost more than the purchase price" : "Repairs cost over half of the purchase price",
                        $"/management/repair-replace?device={d.DeviceId}"));
                }
            }
        }
        return new DeviceInsightsSummary(warranty, maintenance, cost, rows.Take(6).ToList());
    }
}
