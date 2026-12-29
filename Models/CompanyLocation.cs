
namespace HomeMindOrange1.Models
{
    public class CompanyLocation
    {
        public int CompanyLocationId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;

        public decimal? MonthlyMaintenanceBudget { get; set; }

        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public ICollection<Device> Devices { get; set; }= new List<Device>();
    }
}
