namespace HomeMindOrange1.Models;

public class ContactMessageReply
{
    // One server-created form token per reply attempt also prevents double submission.
    public Guid ContactMessageReplyId { get; set; }
    public int ContactMessageId { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; set; }
    public DateTime? FailedAt { get; set; }
}
