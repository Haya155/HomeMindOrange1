
namespace HomeMindOrange1.Models;

public class ProviderPlan
{
    public int ProviderPlanId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string ProviderType { get; set; } = string.Empty;

    public decimal MonthlyPrice { get; set; }

    public string Currency { get; set; } = "JOD";

    public int TrialDays { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    public ICollection<ProviderSubscription> Subscriptions { get; set; }
        = new List<ProviderSubscription>();
}
