using HomeMindOrange1.Models;

namespace HomeMindOrange1.ViewModels
{
    public class AdminAgentViewModel
    {
        public ServiceCenter Center { get; set; } = null!;
        public ProviderSubscription? Subscription { get; set; }
        public string SubscriptionStatus { get; set; } = "";
    }
}
