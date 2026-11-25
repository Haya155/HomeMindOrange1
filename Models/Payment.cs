
namespace HomeMindOrange1.Models;

public class Payment
{
    public int PaymentId { get; set; }

    public int ServiceRequestId { get; set; }
    public ServiceRequest ServiceRequest { get; set; } = null!;

    public decimal Amount { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string PaymentStatus { get; set; } = "Pending";

    public DateTime? PaidAt { get; set; }
}
