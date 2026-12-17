using HomeMindOrange1.Models;

namespace HomeMindOrange1.ViewModels;

public record SubscriptionReceiptViewModel(
    SubscriptionTransaction Payment,
    string Plan,
    string PayerName,
    string PayerEmail,
    decimal UsdCharged)
{
    // Receipt number shown to the customer, for example HM-20261216-1A2B3C4D.
    public string Number => $"HM-{Payment.CreatedAt:yyyyMMdd}-{Payment.Id.ToString("N")[..8].ToUpperInvariant()}";
}
