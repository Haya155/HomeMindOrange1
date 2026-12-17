using HomeMindOrange1.Services;

namespace HomeMindOrange1.ViewModels;

public record AiFeaturesPanelModel(bool Unlocked, DeviceInsightsSummary Insights, string PlansUrl);
