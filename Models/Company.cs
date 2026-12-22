
namespace HomeMindOrange1.Models
{
    public class Company
    {
        public bool RequiresVerification { get; set; }
        public bool IsApproved { get; set; }
        public bool IsRejected { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? RejectionReason { get; set; }
        public int CompanyId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ContactEmail { get; set; }
        public string? PhoneNumber { get; set; }

            public string? BusinessRegistrationNumber { get; set; }
    public string? AuthorizedRepresentative { get; set; }
    public string? RepresentativeJobTitle { get; set; }
    public string? BusinessType { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        public ICollection<CompanyLocation> Locations { get; set; }= new List<CompanyLocation>();

        public ICollection<Device> Devices { get; set; }= new List<Device>();
    }
}
