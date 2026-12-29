using System.ComponentModel.DataAnnotations;
namespace HomeMindOrange1.Models;

// Written before contacting PayPal; retained after cancellation/completion for reconciliation.
public class InvoicePaymentAttempt
{
    public Guid Id { get; set; }
    public int ServiceRequestId { get; set; }
    public ServiceRequest ServiceRequest { get; set; } = null!;
    [MaxLength(450)] public string UserId { get; set; } = "";
    public decimal AmountJod { get; set; }
    public decimal AmountUsd { get; set; }
    [MaxLength(20)] public string State { get; set; } = "Creating";
    public bool IsOpen { get; set; } = true;
    [MaxLength(100)] public string? OrderId { get; set; }
    [MaxLength(100)] public string? CaptureId { get; set; }
    [MaxLength(1000)] public string? ApproveUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
