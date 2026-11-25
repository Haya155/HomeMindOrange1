namespace HomeMindOrange1.Models;

public class ServiceEstimate
{
    public int ServiceEstimateId { get; set; }
    public int ServiceRequestId { get; set; }
    public ServiceRequest ServiceRequest { get; set; } = null!;
    public int? TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public decimal LaborCost { get; set; }
    public decimal PartsCost { get; set; }
    public decimal EstimatedAmount { get; set; }
    public string? WorkDescription { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
    public ICollection<ServiceEstimateItem> Items { get; set; } = new List<ServiceEstimateItem>();
}
