namespace HomeMindOrange1.Models;

public class ServiceEstimateItem
{
    public int ServiceEstimateItemId { get; set; }
    public int ServiceEstimateId { get; set; }
    public ServiceEstimate ServiceEstimate { get; set; } = null!;
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
}
