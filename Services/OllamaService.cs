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
        var messages = new[] { new ChatMessage("system", instructions) }.Concat(history)
            .Select(m => new { role = m.Role, content = m.Content });
        var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model = "gemma3:4b", stream = false, keep_alive = "30m", messages, options = new { temperature = 0.2, num_predict = 180 } });
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        return result.GetProperty("message").GetProperty("content").GetString() ?? "";
    }
    public record ChatMessage(string Role, string Content);
}
