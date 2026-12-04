using HomeMindOrange1.Models;

namespace HomeMindOrange1.ViewModels;

public class AdminSubscriptionViewModel
{
    public ProviderSubscription Subscription { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime EndDate { get; set; }
}
