
namespace HomeMindOrange1.Models;

public class AIConversation
{
    public int AIConversationId { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string? Summary { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AIMessage> Messages { get; set; }
        = new List<AIMessage>();

    public ICollection<ServiceRequest> ServiceRequests { get; set; }
        = new List<ServiceRequest>();
}
