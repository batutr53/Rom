using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public sealed record GameModuleRuntimePlan(
    string ModuleId,
    string ModuleName,
    string RuntimeKind,
    InputDispatchMode InputMode,
    AutoAttackPreset DefaultPreset,
    ClientPerformancePreset PerformancePreset,
    string TargetAcquireKey,
    string BasicAttackKey,
    IReadOnlyList<string> WindowTitleKeywords,
    IReadOnlyList<string> ProcessKeywords,
    IReadOnlyList<string> SharedCapabilities,
    IReadOnlyList<string> ModuleCapabilities)
{
    public string Summary => $"{ModuleName}: {RuntimeKind} / {InputMode} / {PerformancePreset}";
}

public static class GameModuleRuntimeService
{
    public static GameModuleRuntimePlan BuildPlan(GameModuleDefinition module)
    {
        var performancePreset = ClientPerformancePreset.DengeliFarm;

        return new GameModuleRuntimePlan(
            module.Id,
            module.DisplayName,
            module.Defaults.ModuleKind,
            module.Defaults.RecommendedInputMode,
            module.Defaults.DefaultPreset,
            performancePreset,
            module.Defaults.TargetAcquireKey,
            module.Defaults.BasicAttackKey,
            module.Defaults.WindowTitleKeywords,
            module.Defaults.ProcessKeywords,
            module.SharedFeatures,
            module.ModuleFeatures);
    }
}
