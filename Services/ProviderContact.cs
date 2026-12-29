namespace HomeMindOrange1.Services;

public static class ProviderContact
{
    public static string? InternationalNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var input = value.Trim();
        if (input.Any(c => !char.IsAsciiDigit(c) && c != '+' && c != ' ' && c != '-' && c != '(' && c != ')')) return null;
        var digits = new string(input.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith("00", StringComparison.Ordinal)) digits = digits[2..];
        else if (digits.Length == 10 && digits.StartsWith("07", StringComparison.Ordinal)) digits = "962" + digits[1..];
        if (digits.Length < 8 || digits.Length > 15 || digits[0] == '0') return null;
        // Do not turn an ambiguous unprefixed foreign/local number into a guessed country code.
        if (!input.StartsWith('+') && !input.StartsWith("00", StringComparison.Ordinal) && !digits.StartsWith("962", StringComparison.Ordinal)) return null;
        return digits;
    }
}
