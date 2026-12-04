using HomeMindOrange1.Models;

namespace HomeMindOrange1.ViewModels
{
    public class AdminUserViewModel
    {
        public ApplicationUser User { get; set; } = null!;
        public string Role { get; set; } = "";
        public bool Suspended { get; set; }
        public Company? Company { get; set; }
        public int DeviceCount { get; set; }
        public int RequestCount { get; set; }
        public ProviderSubscription? Subscription { get; set; }
    }
}
