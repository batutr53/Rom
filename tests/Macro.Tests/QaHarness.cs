using BabeMacro.UI.Services;

namespace BabeMacro.Macro.Tests;

internal static class QaHarness
{
    public static bool ModulePacksHavePresets()
    {
        return GameModulePackService.DescribeAll().All(pack =>
            pack.PresetNames.Count > 0
            && pack.WindowTitleKeywords.Count > 0
            && !string.IsNullOrWhiteSpace(pack.RecommendedSetup));
    }

    public static bool QaProfilesAreHealthyEnough()
    {
        return MacroQaService.CreateTestProfiles().All(profile =>
        {
            var module = GameModuleCatalog.Modules.First(item => item.Id == profile.GameModuleId);
            var report = MacroQaService.Analyze(profile, module);
            return report.Score >= 70 && report.Items.Count > 0;
        });
    }

    public static bool ProfileTemplatesMatchModules()
    {
        var templates = ProfileTemplateCatalogService.GetTemplates();
        return templates.Count >= 3
            && templates.All(item => item.Profile.Clients.Count > 0)
            && GameModuleCatalog.Modules.All(module => ProfileTemplateCatalogService.FindForModule(module) is not null);
    }

    public static bool PerformanceAdvisorRecommendsMultiClientMode()
    {
        var profile = ProfileTemplateCatalogService.GetTemplates().First(item => item.Id == "rise-farm-3-client").Profile;
        foreach (var client in profile.Clients)
        {
            client.IsEnabled = true;
            client.Stats.LastLoopMs = 180;
        }

        var advice = PerformanceAdvisorService.Analyze(profile.Clients);
        return advice.RiskScore >= 35 && advice.Recommendations.Count > 0;
    }
}
