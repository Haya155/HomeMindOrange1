
namespace HomeMindOrange1.Models;

public class ServiceCenter
{
    public bool RequiresVerification { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? RejectionReason { get; set; }
    public bool IsApproved { get; set; }
    public bool IsRejected { get; set; }
    public int ServiceCenterId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }

        public string? BusinessRegistrationNumber { get; set; }
    public string? AuthorizedRepresentative { get; set; }
    public string? RepresentativeJobTitle { get; set; }
    public string? BusinessLicenseNumber { get; set; }

        public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public ICollection<Technician> Technicians { get; set; }
        = new List<Technician>();

    public ICollection<ServiceCenterBrand> Brands { get; set; }
        = new List<ServiceCenterBrand>();
    public ICollection<ShopProduct> ShopProducts { get; set; } = new List<ShopProduct>();
}
