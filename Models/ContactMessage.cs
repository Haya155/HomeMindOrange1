namespace HomeMindOrange1.Models;

public class ContactMessage
{
    public int ContactMessageId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    // Legacy workflow fields are retained to preserve existing database data.
    public string Status { get; set; } = "New";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}
