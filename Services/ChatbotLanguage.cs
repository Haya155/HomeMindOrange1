using System.Globalization;
namespace HomeMindOrange1.Services;

public static class ChatbotLanguage
{
    // Match the latest question's dominant script; identifiers and digits do not choose a language.
    public static bool IsArabic(string? question, bool fallback)
    {
        if (string.IsNullOrWhiteSpace(question)) return fallback;
        int arabic = 0, latin = 0;
        foreach (char c in question)
        {
            if (!char.IsLetter(c)) continue;
            if (c is >= '\u0600' and <= '\u06ff' or >= '\u0750' and <= '\u077f' or >= '\u08a0' and <= '\u08ff') arabic++;
            else if (c is >= 'A' and <= 'Z' or >= 'a' and <= 'z') latin++;
        }
        return arabic == latin ? fallback : arabic > latin;
    }
    public static CultureInfo AnswerCulture(string? question) =>
        CultureInfo.GetCultureInfo(IsArabic(question, CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft) ? "ar-JO" : "en-US");
}
