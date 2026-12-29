using System.Data;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Services;

public enum AIFeature
{
    GeneralQuestions, MaintenanceAdvice, BasicDiagnosis,
    AdvancedDiagnosis, ImageAnalysis, DeviceSpecificDiagnosis,
    MaintenanceHistoryAnalysis, RepairOrReplace, ShopComparison
}

public record AIEntitlement(bool IsPremium, bool IsTrial, int DailyLimit,
    int UsedToday, DateTime? TrialEndDate, DateTime? PaidUntil)
{
    public bool HasAdvancedAccess => IsPremium || IsTrial;
    public bool TrialAvailable => TrialEndDate == null && !IsPremium;
    public int Remaining => Math.Max(0, DailyLimit - UsedToday);
}

public class AISubscriptionService(ApplicationDbContext db)
{
    // The trial starts on first AI access, not on account registration.
    private async Task<AIEntitlement> GetStatusCoreAsync(string userId, DateTime now, bool startTrial)
    {
        var premium = await db.AIPlans.SingleAsync(p => p.IsPremium);
        var free = await db.AIPlans.SingleAsync(p => !p.IsPremium);
        var subscription = await db.AISubscriptions.SingleOrDefaultAsync(s => s.UserId == userId);
        if (subscription == null && startTrial)
        {
            subscription = new AISubscription
            {
                UserId = userId, AIPlanId = free.AIPlanId,
                StartDate = now, TrialEndDate = now.AddDays(premium.TrialDays)
            };
            db.AISubscriptions.Add(subscription);
            await db.SaveChangesAsync();
        }
        bool trial = subscription != null && now < subscription.TrialEndDate;
        bool paid = subscription?.PaidUntil is DateTime paidUntil && paidUntil > now;
        bool hasPremium = trial || paid;
        // Jordan currently uses UTC+3; count messages by Jordan calendar day.
        var start = now.AddHours(3).Date.AddHours(-3);
        var end = start.AddDays(1);
        int used = await db.AIUsageLogs.CountAsync(x => x.UserId == userId &&
            x.CreatedAt >= start && x.CreatedAt < end);
        return new AIEntitlement(paid, trial && !paid,
            hasPremium ? premium.DailyMessageLimit : free.DailyMessageLimit,
            used, subscription?.TrialEndDate, subscription?.PaidUntil);
    }

    public async Task<AIEntitlement> GetStatusAsync(string userId)
    {
        return await GetStatusCoreAsync(userId, DateTime.UtcNow, false);
    }

    public static bool IsPremiumFeature(AIFeature feature) => feature switch
    {
        AIFeature.GeneralQuestions or AIFeature.MaintenanceAdvice or AIFeature.BasicDiagnosis or AIFeature.ShopComparison => false,
        _ => true
    };

    // Call before sending a request to the AI provider. Each accepted attempt uses one message.
    public async Task<(bool Allowed, string Reason, long UsageId)> TryUseAsync(string userId, AIFeature feature, bool customerDiagnosis = false)
    {
        if (!Enum.IsDefined(feature)) return (false, "InvalidFeature", 0);
        for (int attempt = 0; ; attempt++)
        {
            try { return await ReserveAsync(userId, feature, customerDiagnosis); }
            catch (DbUpdateException ex) when (attempt == 0 && ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && (sql.Number == 2601 || sql.Number == 2627) && ex.Entries.Any(e => e.Entity is AISubscription))
            {
                foreach (var entry in ex.Entries) entry.State = EntityState.Detached;
            }
        }
    }

    private async Task<(bool Allowed, string Reason, long UsageId)> ReserveAsync(string userId, AIFeature feature, bool customerDiagnosis)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // Serialize reservations per account, including the first trial creation.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM AspNetUsers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {userId}");
        var now = DateTime.UtcNow;
        var status = await GetStatusCoreAsync(userId, now, true);
        if (IsPremiumFeature(feature) && !(customerDiagnosis && feature == AIFeature.AdvancedDiagnosis) && !status.HasAdvancedAccess)
        {
            await tx.CommitAsync();
            return (false, "PremiumRequired", 0);
        }
        if (status.Remaining == 0)
        {
            await tx.CommitAsync();
            return (false, "DailyLimitReached", 0);
        }
        var log = new AIUsageLog { UserId = userId, Feature = feature.ToString(), CreatedAt = now };
        db.AIUsageLogs.Add(log);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, "Allowed", log.AIUsageLogId);
    }
    public async Task RefundAsync(string userId, long usageId)
    {
        await db.AIUsageLogs.Where(x => x.UserId == userId && x.AIUsageLogId == usageId).ExecuteDeleteAsync();
    }
}
