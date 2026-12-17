using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
namespace HomeMindOrange1.ViewModels;
public record AIPlansViewModel(AIPlan Free, AIPlan Premium, AIEntitlement Status, DeviceInsightsSummary? Insights = null)
{
    // Warranty, maintenance and repair-or-replace features need devices, so providers do not see them.
    public bool ShowDeviceInsights => Insights != null;
}
