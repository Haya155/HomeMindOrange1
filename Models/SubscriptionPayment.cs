
namespace HomeMindOrange1.Models;

public class SubscriptionPayment
{
    public int SubscriptionPaymentId { get; set; }

    public int ProviderSubscriptionId { get; set; }
    public ProviderSubscription Subscription { get; set; } = null!;

    public decimal Amount { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string PaymentStatus { get; set; } = "Pending";

    public DateTime? PaidAt { get; set; }
}
