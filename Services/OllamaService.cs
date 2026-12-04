using System.Text.Json;
namespace HomeMindOrange1.Services;
public class OllamaService
{
    private readonly HttpClient _httpClient;
    public OllamaService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromMinutes(5);
    }
    public Task<string> AskAsync(string instructions, string question) =>
        AskAsync(instructions, new[] { new ChatMessage("user", question) });
    public async Task<string> AskAsync(string instructions, IEnumerable<ChatMessage> history)
    {
        var messages = new[] { new ChatMessage("system", instructions + Concise) }.Concat(history)
            .Select(m => new { role = m.Role, content = m.Content });
        using var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model = "gemma3:4b", stream = false, keep_alive = "30m", messages, options = new { temperature = 0.2, num_predict = 1600 } });
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        return CompleteAnswer(result);
    }
    public async Task<string> AskImageAsync(string instructions, string question, string image)
    {
        var messages = new object[] { new { role = "system", content = instructions + Concise }, new { role = "user", content = question, images = new[] { image } } };
        using var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model = "gemma3:4b", stream = false, messages, options = new { temperature = 0.2, num_predict = 1600 } });
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        return CompleteAnswer(result);
    }
    private const string Concise = " Respond in the user language. Keep the answer concise (around 150 words), prioritize safe checks and finish every sentence. Do not suggest opening electrical or refrigerant components. For warranty-covered devices recommend authorized service when needed.";
    private static string CompleteAnswer(JsonElement result)
    {
        if (result.TryGetProperty("done_reason", out var reason) && reason.GetString() == "length")
            throw new InvalidOperationException("AI response exceeded its output limit.");
        var answer = result.GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(answer)) throw new InvalidOperationException("Empty AI response.");
        return answer;
    }
    public record ChatMessage(string Role, string Content);
}
