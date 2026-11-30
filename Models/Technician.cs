
namespace HomeMindOrange1.Models;

public class Technician
{
    public int TechnicianId { get; set; }

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public string? StaffName { get; set; }
    public string? StaffPhone { get; set; }

    // Independent or Authorized
    public string TechnicianType { get; set; } = "Independent";

    public int? ServiceCenterId { get; set; }
    public ServiceCenter? ServiceCenter { get; set; }

    public int? CompanyId { get; set; }
    public Company? Company { get; set; }

    public string? Specialization { get; set; }
    public int YearsOfExperience { get; set; }
    public bool IsAvailable { get; set; } = true;
    
    public bool IsApproved { get; set; } = false;

    public bool IsRejected { get; set; } = false;
    public string? ServiceArea { get; set; }

    public ICollection<TechnicianCategory> Categories { get; set; }
        = new List<TechnicianCategory>();

    public ICollection<ServiceRequest> AssignedRequests { get; set; }
        = new List<ServiceRequest>();
}
