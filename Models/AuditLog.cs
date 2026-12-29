using System.ComponentModel.DataAnnotations;

namespace HomeMindOrange1.Models;

public class AuditLog
{
    public long AuditLogId { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(80)] public string Action { get; set; } = "";
    [MaxLength(80)] public string EntityType { get; set; } = "";
    [MaxLength(450)] public string EntityId { get; set; } = "";
    [MaxLength(500)] public string Description { get; set; } = "";
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsSuccessful { get; set; }
}
