using System.Text.Json;
using HomeMindOrange1.Models;
namespace HomeMindOrange1.Services;

public static class ServiceSummaryEvidence
{
    // Partition by character budget rather than silently dropping old customer observations.
    // sourceId always points to the original persisted turn; callers still validate each quote.
    public static async Task<JsonElement[]> ExtractAsync(OllamaService ai, string instructions, IReadOnlyList<AIMessage> messages)
    {
        if (messages.Count == 0) throw new InvalidOperationException("No conversation evidence.");
        var facts = new List<JsonElement>();
        var batch = new List<object>();
        var size = 0;
        async Task FlushAsync()
        {
            if (batch.Count == 0) return;
            var transcript = JsonSerializer.Serialize(new { conversation = batch }, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            using var document = JsonDocument.Parse(await ai.SummarizeServiceAsync(instructions, transcript));
            var extracted = document.RootElement.GetProperty("facts");
            if (extracted.ValueKind != JsonValueKind.Array) throw new InvalidOperationException("Invalid summary evidence.");
            facts.AddRange(extracted.EnumerateArray().Select(x => x.Clone()));
            batch.Clear(); size = 0;
        }
        foreach (var message in messages)
        {
            for (int start = 0; start < message.Content.Length; start += 3000)
            {
                var text = message.Content.Substring(start, Math.Min(3000, message.Content.Length - start));
                // JSON escaping may expand content, so use the serialized item size.
                var item = new { sourceId = message.AIMessageId, speaker = message.Sender == "User" ? "CUSTOMER" : "ASSISTANT", text };
                var itemSize = JsonSerializer.Serialize(item).Length;
                if (size + itemSize > 7000) await FlushAsync();
                batch.Add(item); size += itemSize;
            }
        }
        await FlushAsync();
        return facts.ToArray();
    }
}
