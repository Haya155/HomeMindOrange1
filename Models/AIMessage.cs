
namespace HomeMindOrange1.Models;

public class AIMessage
{
    public int AIMessageId { get; set; }

    public int AIConversationId { get; set; }
    public AIConversation Conversation { get; set; } = null!;

    public string Sender { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
