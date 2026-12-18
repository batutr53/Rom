using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public static class UserPresetLibraryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string PresetDirectory { get; } = Path.Combine(DiagnosticsService.AppDataDirectory, "presets");

    public static IReadOnlyList<PresetLibraryItem> Load(GameModuleDefinition module)
    {
        if (!Directory.Exists(PresetDirectory))
        {
            return [];
        }

        var items = new List<PresetLibraryItem>();
        foreach (var file in Directory.EnumerateFiles(PresetDirectory, "*.babemacro-user-preset.json", SearchOption.TopDirectoryOnly))
        {
            try
            {
                var package = JsonSerializer.Deserialize<UserPresetPackage>(File.ReadAllText(file), JsonOptions);
                if (package?.Client is null)
                {
                    continue;
                }

                if (!string.Equals(package.ModuleId, module.Id, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(package.ModuleId, "generic-mmorpg", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                items.Add(new PresetLibraryItem(
                    $"user-{Path.GetFileNameWithoutExtension(file)}",
                    package.Name,
                    package.Description,
                    package.Client,
                    "Kisisel",
                    package.Version));
            }
            catch
            {
                // Ignore invalid user preset files; diagnostics will still include the raw file.
            }
        }

        return items.OrderBy(item => item.Name).ToList();
    }

    public static PresetLibraryItem Save(GameModuleDefinition module, ClientProfile source)
    {
        Directory.CreateDirectory(PresetDirectory);
        var stamp = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss");
        var safeName = SanitizeFileName(source.Name);
        var fileName = $"{SanitizeFileName(module.Id)}-{safeName}-{stamp}.babemacro-user-preset.json";
        var path = Path.Combine(PresetDirectory, fileName);
        var client = Clone(source);
        client.Index = 1;
        client.Name = source.Name;
        client.Target = new WindowTargetSnapshot();
        client.PartyHeal.Target = client.Target;
        client.PartyBuff.Target = client.Target;
        client.Stats = new ClientRuntimeStats();

        var package = new UserPresetPackage
        {
            ModuleId = module.Id,
            ModuleName = module.DisplayName,
            Name = $"{source.Name} User Preset",
            Description = $"{module.DisplayName} icin {source.Name} ayarlarindan kaydedildi.",
            Client = client
        };
        File.WriteAllText(path, JsonSerializer.Serialize(package, JsonOptions));
        return new PresetLibraryItem($"user-{Path.GetFileNameWithoutExtension(path)}", package.Name, package.Description, package.Client, "Kisisel", package.Version);
    }

    public static bool Delete(PresetLibraryItem item)
    {
        if (!item.Id.StartsWith("user-", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var fileName = item.Id["user-".Length..] + ".json";
        var path = Path.Combine(PresetDirectory, fileName);
        if (!File.Exists(path))
        {
            return false;
        }

        File.Delete(path);
        return true;
    }

    private static T Clone<T>(T value)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions);
        return JsonSerializer.Deserialize<T>(json, JsonOptions)!;
    }

    private static string SanitizeFileName(string value)
    {
        var safe = string.Join("_", value.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(safe) ? "preset" : safe;
    }

    private sealed class UserPresetPackage
    {
        public string Format { get; set; } = "BabeMacro.UserPreset";
        public string Version { get; set; } = "1.0";
        public string ModuleId { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ClientProfile Client { get; set; } = ClientProfile.CreateDefault(1);
    }
}
