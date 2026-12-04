namespace HomeMindOrange1.Models;

public class AIPlan
{
    public int AIPlanId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal MonthlyPrice { get; set; }
    public int DailyMessageLimit { get; set; }
    public int TrialDays { get; set; }
    public bool IsPremium { get; set; }
}
