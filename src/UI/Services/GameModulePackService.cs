using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public static class GameModulePackService
{
    public static GameModulePackInfo Describe(GameModuleDefinition module)
    {
        var builtInPresets = PresetLibraryService.GetPresets(module);
        return new GameModulePackInfo(
            module.Id,
            module.DisplayName,
            module.Status,
            module.Defaults.Version,
            module.Defaults.ModuleKind,
            module.Defaults.DefaultPreset,
            module.Defaults.RecommendedInputMode,
            module.Defaults.WindowTitleKeywords,
            module.Defaults.ProcessKeywords,
            builtInPresets.Select(item => item.Name).ToList(),
            module.SharedFeatures,
            module.ModuleFeatures,
            BuildRecommendedSetup(module));
    }

    public static IReadOnlyList<GameModulePackInfo> DescribeAll()
    {
        return GameModuleCatalog.Modules.Select(Describe).ToList();
    }

    public static string BuildManifestText()
    {
        var packs = DescribeAll();
        return string.Join(Environment.NewLine + Environment.NewLine, packs.Select(pack =>
            $"{pack.DisplayName} [{pack.Status}] v{pack.DefaultsVersion}" + Environment.NewLine +
            $"Runtime: {pack.ModuleKind} / {pack.RecommendedInputMode} / {pack.DefaultPreset}" + Environment.NewLine +
            $"Window: {string.Join(", ", pack.WindowTitleKeywords)}" + Environment.NewLine +
            $"Process: {string.Join(", ", pack.ProcessKeywords)}" + Environment.NewLine +
            $"Presets: {string.Join(", ", pack.PresetNames)}" + Environment.NewLine +
            $"Setup: {pack.RecommendedSetup}"));
    }

    private static string BuildRecommendedSetup(GameModuleDefinition module)
    {
        if (module.Id.Contains("rise", StringComparison.OrdinalIgnoreCase))
        {
            return "Emulator penceresi sec, HP/MP alanlarini kalibre et, Rise Low CPU veya BlueStacks presetini uygula.";
        }

        if (module.Id.Contains("knight", StringComparison.OrdinalIgnoreCase))
        {
            return "Knight penceresini sec, Archer/Assassin/Priest presetini uygula, mob OCR alanini slot ismine gore daralt.";
        }

        return "Genel MMORPG profilinden basla, once bar alanlarini ve hedef OCR alanini kaydet, sonra kisisel preset olustur.";
    }
}

public sealed record GameModulePackInfo(
    string ModuleId,
    string DisplayName,
    string Status,
    int DefaultsVersion,
    string ModuleKind,
    AutoAttackPreset DefaultPreset,
    InputDispatchMode RecommendedInputMode,
    IReadOnlyList<string> WindowTitleKeywords,
    IReadOnlyList<string> ProcessKeywords,
    IReadOnlyList<string> PresetNames,
    IReadOnlyList<string> SharedFeatures,
    IReadOnlyList<string> ModuleFeatures,
    string RecommendedSetup);
