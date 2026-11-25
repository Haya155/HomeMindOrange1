
namespace HomeMindOrange1.Models
{
    public class Company
    {
        public int CompanyId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ContactEmail { get; set; }
        public string? PhoneNumber { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        public ICollection<CompanyLocation> Locations { get; set; }= new List<CompanyLocation>();

        public ICollection<Device> Devices { get; set; }= new List<Device>();
    }
}
