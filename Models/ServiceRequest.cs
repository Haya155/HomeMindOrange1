namespace HomeMindOrange1.Models;

public class ServiceRequest
{
    public int ServiceRequestId { get; set; }
    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public int? ConversationId { get; set; }
    public AIConversation? Conversation { get; set; }
    public int? TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public int? ServiceCenterId { get; set; }
    public ServiceCenter? ServiceCenter { get; set; }
    public string ProblemTitle { get; set; } = string.Empty;
    public string ProblemDescription { get; set; } = string.Empty;
    public string ServiceType { get; set; } = "Repair";
    public string? ServiceLocation { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string DirectionsUrl => "https://www.google.com/maps/dir/?api=1&destination=" + Uri.EscapeDataString(Latitude.HasValue && Longitude.HasValue ? FormattableString.Invariant($"{Latitude},{Longitude}") : ServiceLocation ?? "");
    public DateTime? PreferredDate { get; set; }
    public string? PreferredTime { get; set; }
    public string? ProblemPhotoPath { get; set; }
    public string WarrantyStatus { get; set; } = "Expired";
    public string RequestStatus { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public ICollection<RequestStatusHistory> StatusHistory { get; set; } = new List<RequestStatusHistory>();
    public ICollection<ServiceEstimate> Estimates { get; set; } = new List<ServiceEstimate>();
    public ServiceInvoice? Invoice { get; set; }
    public WarrantyClaim? WarrantyClaim { get; set; }
    public Payment? Payment { get; set; }
    public Review? Review { get; set; }
    public ServiceProblemReport? ProblemReport { get; set; }
}
