using HomeMindOrange1.Models;
namespace HomeMindOrange1.Services;

public sealed class ChatbotContextService
{
    private const string RequestPrefix = "ChatbotRequest:";
    private const string BranchPrefix = "ChatbotBranch:";
    public int? PreviousRequest(AIConversation conversation)
    {
        var marker = conversation.Messages.Where(m => m.Sender == "System" && m.Content.StartsWith(RequestPrefix, StringComparison.Ordinal)).OrderByDescending(m => m.AIMessageId).FirstOrDefault();
        return marker != null && int.TryParse(marker.Content[RequestPrefix.Length..], out var id) && id > 0 ? id : null;
    }
    public void RememberRequest(AIConversation conversation, int? id)
        => conversation.Messages.Add(new AIMessage { Sender = "System", Content = RequestPrefix + (id ?? 0) });
    public int? PreviousBranch(AIConversation conversation)
    {
        var marker = conversation.Messages.Where(m => m.Sender == "System" && m.Content.StartsWith(BranchPrefix, StringComparison.Ordinal)).OrderByDescending(m => m.AIMessageId).FirstOrDefault();
        return marker != null && int.TryParse(marker.Content[BranchPrefix.Length..], out var id) && id > 0 ? id : null;
    }
    public void RememberBranch(AIConversation conversation, int? id)
        => conversation.Messages.Add(new AIMessage { Sender = "System", Content = BranchPrefix + (id ?? 0) });
    public string ClassificationInput(AIConversation conversation, string question)
    {
        var history = conversation.Messages.Where(m => m.Sender is "User" or "AI" or "Work").OrderBy(m => m.AIMessageId).TakeLast(6)
            .Select(m => new { m.Sender, Content = m.Sender == "User" ? m.Content[..Math.Min(m.Content.Length, 600)] : "[assistant response]" }).ToArray();
        return System.Text.Json.JsonSerializer.Serialize(new { history, question, hasPreviousRequest = PreviousRequest(conversation).HasValue, hasPreviousBranch = PreviousBranch(conversation).HasValue });
    }
}
