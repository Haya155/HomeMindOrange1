namespace HomeMindOrange1.Models;

public class AISubscription
{
    public int AISubscriptionId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public int AIPlanId { get; set; }
    public AIPlan Plan { get; set; } = null!;
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime TrialEndDate { get; set; }
    public DateTime? PaidUntil { get; set; }
}
