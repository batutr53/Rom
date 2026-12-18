using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using BabeMacro.Core.Automation;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public static class PresetMarketplaceService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string CatalogPath => Path.Combine(DiagnosticsService.AppDataDirectory, "preset-marketplace.json");

    public static IReadOnlyList<PresetLibraryItem> Load(GameModuleDefinition module)
    {
        EnsureCatalogExists();
        try
        {
            var catalog = JsonSerializer.Deserialize<PresetMarketplaceCatalog>(File.ReadAllText(CatalogPath), JsonOptions)
                ?? new PresetMarketplaceCatalog();
            return catalog.Presets
                .Where(item => item.IsEnabled)
                .Where(item => string.Equals(item.ModuleId, module.Id, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.ModuleId, "all", StringComparison.OrdinalIgnoreCase))
                .Select(ToPreset)
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    private static void EnsureCatalogExists()
    {
        if (File.Exists(CatalogPath) && File.ReadAllText(CatalogPath).Contains("v3", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        Directory.CreateDirectory(DiagnosticsService.AppDataDirectory);
        var catalog = new PresetMarketplaceCatalog
        {
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            Presets =
            [
                CreateCatalogItem("rise-mobile-low-cpu", "rise-online-mobile", "Marketplace Rise Low CPU", "Uzun farm icin OCR ve input yukunu azaltan resmi marketplace preseti.", AutoAttackPreset.LowCpuFarm, "Farm"),
                CreateCatalogItem("rise-mobile-support", "rise-online-mobile", "Marketplace Rise Support", "Support client icin daha dengeli loop, heal/buff hazirligi ve dusuk capture yuku.", AutoAttackPreset.PriestSupport, "Support"),
                CreateCatalogItem("rise-mobile-fast-test", "rise-online-mobile", "Marketplace Rise Hizli Test", "Kurulum ve alan kalibrasyonu sirasinda hizli tepki veren test preseti.", AutoAttackPreset.Custom, "Test"),
                CreateCatalogItem("knight-archer-safe", "knight-online", "Marketplace Knight Archer Safe", "Knight archer farm icin kontrollu 3-5 ritmi ve dengeli performans.", AutoAttackPreset.RogueArcherFarm, "Farm"),
                CreateCatalogItem("knight-priest-support", "knight-online", "Marketplace Knight Priest Support", "Priest support senaryolari icin heal/buff odakli guvenli baslangic.", AutoAttackPreset.PriestSupport, "Support"),
                CreateCatalogItem("knight-assassin-burst", "knight-online", "Marketplace Knight Assassin Burst", "Assassin combo testleri icin daha hizli global delay ve kontrollu burst davranisi.", AutoAttackPreset.RogueAssassin, "Combo"),
                CreateCatalogItem("generic-calibration", "all", "Marketplace Kalibrasyon Test", "Yeni oyun profilinde alan secimi ve test icin sade preset.", AutoAttackPreset.Custom, "Test")
            ]
        };
        File.WriteAllText(CatalogPath, JsonSerializer.Serialize(catalog, JsonOptions));
    }

    private static PresetMarketplaceItem CreateCatalogItem(
        string id,
        string moduleId,
        string name,
        string description,
        AutoAttackPreset preset,
        string group)
    {
        var client = ClientProfile.CreateDefault(1);
        client.Name = name;
        client.GroupName = group;
        client.PerformanceMode = preset == AutoAttackPreset.LowCpuFarm ? ClientPerformanceMode.DusukYuk : ClientPerformanceMode.Dengeli;
        if (AutoAttackPresetFactory.Create(preset) is { } autoAttack)
        {
            client.AutoAttack = autoAttack;
        }

        return new PresetMarketplaceItem
        {
            Id = id,
            ModuleId = moduleId,
            Name = name,
            Description = description,
            Client = client,
            Tags = $"{group.ToLowerInvariant()};official;v3;{moduleId.Replace("-online", string.Empty)}",
            Rating = group == "Test" ? 4.7 : moduleId == "all" ? 4.6 : 4.9,
            Downloads = group == "Support" ? 860 : moduleId == "all" ? 420 : 1250
        };
    }

    private static PresetLibraryItem ToPreset(PresetMarketplaceItem item)
    {
        return new PresetLibraryItem(
            $"market-{item.Id}",
            item.Name,
            item.Description,
            item.Client,
            "Marketplace",
            item.Version,
            item.ModuleId,
            item.Tags,
            item.Rating,
            item.Downloads);
    }

    private sealed class PresetMarketplaceCatalog
    {
        public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
        public List<PresetMarketplaceItem> Presets { get; set; } = [];
    }

    private sealed class PresetMarketplaceItem
    {
        public string Id { get; set; } = string.Empty;
        public string ModuleId { get; set; } = "all";
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public string Version { get; set; } = "1.0";
        public string Tags { get; set; } = "official;stable";
        public double Rating { get; set; } = 4.8;
        public int Downloads { get; set; } = 0;
        public ClientProfile Client { get; set; } = ClientProfile.CreateDefault(1);
    }
}
