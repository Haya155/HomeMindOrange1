
namespace HomeMindOrange1.Models;

public class ServiceProblemReport
{
    public int ServiceProblemReportId { get; set; }

    public int ServiceRequestId { get; set; }
    public ServiceRequest ServiceRequest { get; set; } = null!;

    public string ProblemType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string? PhotoPath { get; set; }

    public string Status { get; set; } = "Pending";
    public string? ResolutionNotes { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
