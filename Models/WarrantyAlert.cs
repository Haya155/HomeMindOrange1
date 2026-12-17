namespace HomeMindOrange1.Models;

/// <summary>Durable idempotency record for an owner-visible warranty milestone.</summary>
public class WarrantyAlert
{
    public int WarrantyAlertId { get; set; }
    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;
    public string OwnerKey { get; set; } = string.Empty;
    public string Milestone { get; set; } = string.Empty;
    public DateTime WarrantyDate { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
