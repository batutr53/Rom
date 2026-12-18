using System.IO;
using System.Text.Json;

namespace BabeMacro.UI.Services;

public sealed class GameLauncherState
{
    public string LastModuleId { get; set; } = GameModuleCatalog.Default.Id;
    public List<string> RecentModuleIds { get; set; } = [];
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public static class GameLauncherStateService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static string StatePath => Path.Combine(DiagnosticsService.AppDataDirectory, "launcher-state.json");

    public static GameLauncherState Load()
    {
        try
        {
            if (!File.Exists(StatePath))
            {
                return new GameLauncherState();
            }

            var state = JsonSerializer.Deserialize<GameLauncherState>(File.ReadAllText(StatePath), JsonOptions)
                ?? new GameLauncherState();
            state.RecentModuleIds ??= [];
            return state;
        }
        catch
        {
            return new GameLauncherState();
        }
    }

    public static void SaveSelected(GameModuleDefinition module)
    {
        var state = Load();
        state.LastModuleId = module.Id;
        state.RecentModuleIds.RemoveAll(id => string.Equals(id, module.Id, StringComparison.OrdinalIgnoreCase));
        state.RecentModuleIds.Insert(0, module.Id);
        state.RecentModuleIds = state.RecentModuleIds.Take(8).ToList();
        state.UpdatedAtUtc = DateTimeOffset.UtcNow;

        Directory.CreateDirectory(DiagnosticsService.AppDataDirectory);
        File.WriteAllText(StatePath, JsonSerializer.Serialize(state, JsonOptions));
    }
}

public sealed class GameModuleSelectionItem
{
    public GameModuleSelectionItem(GameModuleDefinition module, bool isLastSelected, int recentRank)
    {
        Module = module;
        IsLastSelected = isLastSelected;
        RecentRank = recentRank;
    }

    public GameModuleDefinition Module { get; }
    public bool IsLastSelected { get; }
    public int RecentRank { get; }
    public string Id => Module.Id;
    public string DisplayName => Module.DisplayName;
    public string ShortName => Module.ShortName;
    public string Subtitle => Module.Subtitle;
    public string Description => Module.Description;
    public string ImagePath => Module.ImagePath;
    public string AccentColor => Module.AccentColor;
    public string Status => Module.Status;
    public bool IsAvailable => Module.IsAvailable;
    public IReadOnlyList<string> SharedFeatures => Module.SharedFeatures;
    public IReadOnlyList<string> ModuleFeatures => Module.ModuleFeatures;
    public string RecentText => IsLastSelected ? "Son acilan" : RecentRank > 0 ? $"Son {RecentRank}" : string.Empty;
    public string CoreSummary => $"{Module.SharedFeatures.Count} ortak sistem / {Module.ModuleFeatures.Count} oyun ozel modul";
    public string ProfileStorageText => $"Profil: {Module.ProfileName}.json";
    public string ModuleFeatureText => string.Join(" / ", Module.ModuleFeatures.Take(3));
}
