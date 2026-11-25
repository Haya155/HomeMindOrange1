using HomeMindOrange1.Models;

namespace HomeMindOrange1.ViewModels
{
    public class IndividualDashboardViewModel
    {
        public string FullName { get; set; } = string.Empty;
        public int DeviceCount { get; set; }
        public int RequestCount { get; set; }
        public int ActiveCount { get; set; }
        public int WarrantyCount { get; set; }
        public List<ServiceRequest> RecentServices { get; set; } = new();
        public Device? ExpiringDevice { get; set; }
        public List<Device> Devices { get; set; } = new();
    }
}
