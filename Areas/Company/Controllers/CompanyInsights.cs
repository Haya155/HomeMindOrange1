using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.EntityFrameworkCore;
namespace HomeMindOrange1.Areas.Company.Controllers;
public class CompanyInsights
{
    public record Branch(int? Id, string Name, int Devices, int Open, decimal Paid, decimal? Budget, int RepairsThisMonth, int ServicesThisMonth)
    {
        public decimal? BudgetUsedPercent => Budget is > 0 ? Paid / Budget.Value * 100m : null;
        public string BudgetUsageState => Budget is null ? "unset" :
            Budget <= 0 ? (Paid > 0 ? "danger" : "zero") :
            Paid >= Budget ? "danger" : Paid >= Budget.Value * 0.75m ? "warning" : "normal";
    }
    public record Asset(int Id, string Name, string Branch, int Repairs, decimal Paid, decimal? PurchasePrice, DateTime? Due, DateTime? Warranty, int ReminderDays);
    public List<Branch> Branches { get; } = new();
    public List<Asset> Assets { get; } = new();
    public DateTime Today { get; } = DateTime.UtcNow.AddHours(3).Date;
    public static async Task<CompanyInsights> Load(ApplicationDbContext db, int companyId, int? locationId = null)
    {
        var result = new CompanyInsights();
        var today = result.Today;
        var start = new DateTime(today.Year, today.Month, 1).AddHours(-3);
        var end = start.AddHours(3).AddMonths(1).AddHours(-3);
        var locations = await db.CompanyLocations.AsNoTracking().Where(l => l.CompanyId == companyId && (!locationId.HasValue || l.CompanyLocationId == locationId)).ToListAsync();
        var devices = await db.Devices.AsNoTracking().Where(d => d.CompanyId == companyId && (!locationId.HasValue || d.CompanyLocationId == locationId)).Include(d => d.ServiceRequests).ThenInclude(r => r.Payment).AsSplitQuery().ToListAsync();
        foreach (var location in locations)
            AddBranch(location.CompanyLocationId, location.Name, location.MonthlyMaintenanceBudget);
        if (devices.Any(d => !locations.Any(l => l.CompanyLocationId == d.CompanyLocationId))) AddBranch(null, "Unassigned", null);
        void AddBranch(int? id, string name, decimal? budget)
        {
            var assets = devices.Where(d => id.HasValue ? d.CompanyLocationId == id : !locations.Any(l => l.CompanyLocationId == d.CompanyLocationId)).ToList();
            var requests = assets.SelectMany(d => d.ServiceRequests).ToList();
            result.Branches.Add(new Branch(id, name, assets.Count, requests.Count(r => r.RequestStatus is "Pending" or "Assigned" or "InProgress" or "WaitingApproval" or "Escalated" or "AwaitingPayment"), requests.Where(r => r.Payment?.PaymentStatus == "Paid" && r.Payment.PaidAt >= start && r.Payment.PaidAt < end).Sum(r => r.Payment!.Amount), budget,
                requests.Count(r => r.RequestStatus == "Completed" && r.ServiceType == "Repair" && (r.CompletedAt ?? r.CreatedAt) >= start && (r.CompletedAt ?? r.CreatedAt) < end),
                requests.Count(r => r.RequestStatus == "Completed" && (r.CompletedAt ?? r.CreatedAt) >= start && (r.CompletedAt ?? r.CreatedAt) < end)));
            foreach (var d in assets)
            {
                var completed = d.ServiceRequests.Where(r => r.RequestStatus == "Completed").ToList();
                var last = completed.Where(r => r.ServiceType == "Maintenance").Select(r => (DateTime?)(r.CompletedAt ?? r.CreatedAt)).Append(d.LastServiceDate).Max() ?? d.PurchaseDate;
                var months = d.MaintenanceInterval switch { "Every month" => 1, "Every 3 months" => 3, "Every 6 months" => 6, "Every year" => 12, "No schedule" => 0, _ => HomeMindOrange1.Services.DeviceInsights.MaintenanceMonths };
                result.Assets.Add(new Asset(d.DeviceId, d.Name, name, completed.Count(r => r.ServiceType == "Repair"), d.ServiceRequests.Where(r => r.Payment?.PaymentStatus == "Paid").Sum(r => r.Payment!.Amount), d.PurchasePrice, months > 0 ? last?.Date.AddMonths(months) : null, d.WarrantyEndDate, d.ReminderLead switch { "1 week" => 7, "2 weeks" => 14, "1 month" => 30, _ => 0 }));
            }
        }
        return result;
    }
}
