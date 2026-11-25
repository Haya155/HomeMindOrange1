
namespace HomeMindOrange1.Models;

public class ProviderSubscription
{
    public int ProviderSubscriptionId { get; set; }

    public int ProviderPlanId { get; set; }
    public ProviderPlan Plan { get; set; } = null!;

    public int? TechnicianId { get; set; }
    public Technician? Technician { get; set; }

    public int? ServiceCenterId { get; set; }
    public ServiceCenter? ServiceCenter { get; set; }

    public int? CompanyId { get; set; }
    public Company? Company { get; set; }

    public DateTime StartDate { get; set; } = DateTime.UtcNow;

    public DateTime TrialEndDate { get; set; }

    public DateTime? PaidUntil { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<SubscriptionPayment> Payments { get; set; }
        = new List<SubscriptionPayment>();
}
