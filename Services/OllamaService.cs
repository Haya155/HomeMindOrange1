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
    public async Task<string> AskAsync(string instructions, IEnumerable<ChatMessage> history, CancellationToken cancellationToken = default)
    {
        var messages = new[] { new ChatMessage("system", instructions + Concise) }.Concat(history)
            .Select(m => new { role = m.Role, content = m.Content });
        using var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model = "gemma3:4b", stream = false, keep_alive = "30m", messages, options = new { temperature = 0.2, num_predict = 1600 } }, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        return CompleteAnswer(result);
    }
    // Workspace classification only: constrained output and a bounded, cancellable request.
    // The diagnostic, image and report models are unchanged.
    public async Task<string> ClassifyChatbotAsync(string instructions, string input, string[] allowed, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        var format = new { type = "array", items = new { type = "string", @enum = allowed }, minItems = 1, maxItems = 3 };
        var messages = new[] { new ChatMessage("system", instructions + " Return only the JSON array of operation codes."), new ChatMessage("user", input) }
            .Select(m => new { role = m.Role, content = m.Content });
        using var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model = "gemma3:4b", stream = false, keep_alive = "30m", messages, format,
                options = new { temperature = 0.0, num_ctx = 4096, num_predict = 128 } }, timeout.Token);
        response.EnsureSuccessStatusCode();
        return CompleteAnswer(await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: timeout.Token));
    }
    // Individual diagnostic text only; existing callers and vision remain unchanged.
    public async Task<string> DiagnoseAsync(string instructions, IEnumerable<ChatMessage> history)
    {
        var messages = new[] { new ChatMessage("system", instructions) }.Concat(history).ToArray();
        using var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model = "qwen3.5:9b", stream = false, think = false, keep_alive = "15m",
                messages = messages.Select(m => new { role = m.Role, content = m.Content }),
                options = new { temperature = 0.15, num_ctx = 8192, num_predict = 768 } });
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        var answer = CompleteAnswer(result);
        if (string.IsNullOrWhiteSpace(System.Text.RegularExpressions.Regex.Replace(answer, @"\[[A-Z]+\]", "")))
            throw new InvalidOperationException("Marker-only AI response.");
        return answer;
    }
    public async Task<string> DiagnoseStructuredAsync(string instructions, IEnumerable<ChatMessage> history, object format)
    {
        var messages = new[] { new ChatMessage("system", instructions) }.Concat(history).ToArray();
        using var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model = "qwen3.5:9b", stream = false, think = false, keep_alive = "15m",
                messages = messages.Select(m => new { role = m.Role, content = m.Content }), format,
                options = new { temperature = 0.0, num_ctx = 8192, num_predict = 1200 } });
        response.EnsureSuccessStatusCode();
        return CompleteAnswer(await response.Content.ReadFromJsonAsync<JsonElement>());
    }
    // Dedicated extraction request. The normal chat and image paths are unchanged.
    public async Task<string> SummarizeServiceAsync(string instructions, string transcript)
    {
        var messages = new[] { new ChatMessage("system", instructions),
            new ChatMessage("user", transcript) }
            .Select(m => new { role = m.Role, content = m.Content });
        var itemSchema = new { type = "object", properties = new {
            kind = new { type = "string", @enum = new[] { "symptom", "condition", "check" } },
            sourceId = new { type = "integer" }, evidence = new { type = "string" }, contextEvidence = new { type = "string" }
        }, required = new[] { "kind", "sourceId", "evidence" }, additionalProperties = false };
        var format = new { type = "object", properties = new {
            facts = new { type = "array", items = itemSchema }
        }, required = new[] { "facts" }, additionalProperties = false };
        using var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model = "qwen3.5:9b", stream = false, think = false, keep_alive = "15m", messages, format,
                options = new { temperature = 0.0, num_ctx = 8192, num_predict = 1600 } });
        response.EnsureSuccessStatusCode();
        return CompleteAnswer(await response.Content.ReadFromJsonAsync<JsonElement>());
    }
    public async Task<string> AskImageAsync(string instructions, string question, string image, CancellationToken cancellationToken = default)
    {
        var messages = new object[] { new { role = "system", content = instructions + Concise }, new { role = "user", content = question, images = new[] { image } } };
        using var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model = "gemma3:4b", stream = false, messages, options = new { temperature = 0.2, num_predict = 1600 } }, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        return CompleteAnswer(result);
    }
    // Appliance vision is separate from receipt/label extraction used by Mindo.
    public async Task<string> AnalyzeApplianceImageAsync(string instructions, string question, string image, object? format = null)
    {
        var model = Environment.GetEnvironmentVariable("HOMEMIND_VISION_MODEL");
        if (string.IsNullOrWhiteSpace(model)) model = "qwen2.5vl:latest";
        var messages = new object[] { new { role = "system", content = instructions + Concise },
            new { role = "user", content = question, images = new[] { image } } };
        using var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/chat",
            new { model, stream = false, keep_alive = "5m", messages, format,
                options = new { temperature = 0.0, num_ctx = 4096, num_predict = 768 } });
        response.EnsureSuccessStatusCode();
        return CompleteAnswer(await response.Content.ReadFromJsonAsync<JsonElement>());
    }
    private const string Concise = " LANGUAGE RULE: Detect the language of the user's latest message. If it is Arabic, answer fully in Arabic using clear natural Arabic. If it is English, answer fully in English. Do not translate an Arabic question into English or an English question into Arabic. For mixed-language messages, use the language used for most of the message. Keep technical product names unchanged when helpful. Keep the answer concise (around 150 words), prioritize safe checks and finish every sentence. Do not suggest opening electrical or refrigerant components. For warranty-covered devices recommend authorized service when needed.";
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
