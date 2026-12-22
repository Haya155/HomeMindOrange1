namespace HomeMindOrange1.Services;

public static class JordanTime
{
    private static readonly TimeZoneInfo Zone = FindZone();
    private static TimeZoneInfo FindZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time"); }
    }
    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);
    public static DateTime Today => Now.Date;
    public static bool SlotStarted(DateTime date, int slotIndex)
        => date.Date.AddHours(10 + slotIndex * 2) <= Now;
    public static bool SlotEnded(DateTime date, int slotIndex)
        => date.Date.AddHours(12 + slotIndex * 2) <= Now;
}
