using BabeMacro.UI.Services;

namespace BabeMacro.UI.ViewModels;

public sealed class PresetLibraryItemViewModel
{
    public PresetLibraryItemViewModel(PresetLibraryItem item)
    {
        Item = item;
    }

    public PresetLibraryItem Item { get; }
    public string Id => Item.Id;
    public string Name => Item.Name;
    public string Description => Item.Description;
    public bool IsUserPreset => Id.StartsWith("user-", StringComparison.OrdinalIgnoreCase);
    public bool IsMarketplacePreset => Id.StartsWith("market-", StringComparison.OrdinalIgnoreCase);
    public string SourceText => Item.Source;
    public string VersionText => $"v{Item.Version}";
    public string MetadataText => $"{Item.ModuleId} / {Item.Tags} / {Item.Rating:F1} puan / {Item.Downloads} indirme";
}
