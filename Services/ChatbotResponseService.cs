namespace HomeMindOrange1.Services;

// Compose only server-generated facts. No model-generated amounts or record identifiers.
public static class ChatbotResponseService
{
    public static string Compose(IEnumerable<string> sections) => string.Join("\n\n", sections.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
}
