namespace HomeMindOrange1.Models;

public class WarrantyClaim
{
    public int WarrantyClaimId { get; set; }
    public int ServiceRequestId { get; set; }
    public ServiceRequest ServiceRequest { get; set; } = null!;
    public string Status { get; set; } = "Pending";
    public string? Decision { get; set; }
    public string? DecisionNotes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAt { get; set; }
}
