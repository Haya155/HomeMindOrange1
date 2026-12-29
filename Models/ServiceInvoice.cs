namespace HomeMindOrange1.Models;

public class ServiceInvoice
{
    public int ServiceInvoiceId { get; set; }
    public int ServiceRequestId { get; set; }
    public ServiceRequest ServiceRequest { get; set; } = null!;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "PendingApproval";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(160)] public string? CustomerSignature { get; set; }
    public DateTime? CustomerSignedAt { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(160)] public string? TechnicianSignature { get; set; }
    public DateTime? TechnicianSignedAt { get; set; }
    public ICollection<ServiceInvoiceItem> Items { get; set; } = new List<ServiceInvoiceItem>();
}
