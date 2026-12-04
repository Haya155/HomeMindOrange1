namespace HomeMindOrange1.Services;
public static class AiFeatureInstructions
{
    public static string For(AIFeature feature) => feature switch
    {
        AIFeature.GeneralQuestions => "Answer general appliance questions only. No premium analysis.",
        AIFeature.MaintenanceAdvice => "Give preventive maintenance advice only. No premium analysis.",
        AIFeature.BasicDiagnosis => "Give basic diagnosis and safe external checks only. No advanced, model-specific, history or replacement analysis.",
        AIFeature.AdvancedDiagnosis => "Explain plausible causes, uncertainty, safe checks and when professional diagnosis is needed.",
        AIFeature.DeviceSpecificDiagnosis => "Use supplied manufacturer and model, or ask for them if missing. Never invent model specifications or manuals.",
        AIFeature.MaintenanceHistoryAnalysis => "Analyze supplied service records for recurring faults. State when records are missing or insufficient.",
        AIFeature.RepairOrReplace => "Compare repair and replacement using age, warranty and known costs. Ask for missing estimates; never invent prices. Explain uncertainty.",
        _ => "Do not perform unsupported features."
    };
}
