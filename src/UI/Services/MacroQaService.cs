using System.Text;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public static class MacroQaService
{
    public static MacroQaReport Analyze(AppProfile profile, GameModuleDefinition module)
    {
        var items = new List<MacroQaItem>();
        Add(items, "Modul", !string.IsNullOrWhiteSpace(profile.GameModuleId), "Profil oyun modulune bagli.", "Login sonrasi oyun modulunu sec.");
        Add(items, "Modul Defaults", profile.GameModule.DefaultsVersion >= module.Defaults.Version, $"Defaults v{profile.GameModule.DefaultsVersion}/{module.Defaults.Version}.", "Modul Preseti veya Tumune Modul calistir.");
        Add(items, "Pencere Kurallari", profile.GameModule.WindowTitleKeywords.Count > 0 && profile.GameModule.ProcessKeywords.Count > 0, "Pencere/process anahtarlari tanimli.", "Modul Editor icinde pencere anahtarlarini doldur.");
        Add(items, "Preset Kutuphanesi", PresetLibraryService.GetPresets(module).Count > 0, "Oyun icin yerlesik preset var.", "PresetLibraryService icine oyun preseti ekle.");
        Add(items, "Client", profile.Clients.Count > 0, $"{profile.Clients.Count} client profilde mevcut.", "En az 1 client olustur.");
        Add(items, "Client Limiti", profile.Clients.Count <= 3 || profile.Clients.Any(client => client.PerformanceMode == ClientPerformanceMode.DusukYuk), "Coklu client icin dusuk yuk/dengeli ayar kontrol edildi.", "4+ client kullaniminda Akilli Perf veya Dusuk Yuk modunu uygula.");
        Add(items, "Template", profile.ClientTemplate is not null, profile.ClientTemplate is null ? "Client template yok." : $"Template hazir: {profile.ClientTemplate.Name}", "Template Yap ile temiz client sablonu kaydet.");

        foreach (var client in profile.Clients.OrderBy(client => client.Index))
        {
            Add(items, $"{client.Name} hedef", !client.IsEnabled || client.Target.HasTarget, client.Target.HasTarget ? "Hedef pencere bagli." : "Aktif client hedefsiz.", "Pencere Sec komutunu calistir veya clienti pasife al.");
            Add(items, $"{client.Name} HP/MP", client.Hp.Area.Width > 0 && client.Mp.Area.Width > 0, "HP/MP alanlari dolu.", "HP ve MP alanlarini sec.");
            Add(items, $"{client.Name} skill", !client.AutoAttack.IsEnabled || client.AutoAttack.Skills.Any(skill => skill.IsEnabled), "Auto attack skill listesi kullanilabilir.", "Preset uygula veya en az 1 skill aktif et.");
            Add(items, $"{client.Name} perf", client.PerformanceMode != ClientPerformanceMode.HizliTepki || profile.Clients.Count <= 3, "Performans modu client sayisina uygun.", "Coklu clientta HizliTepki yerine Dengeli/DusukYuk kullan.");
        }

        var score = items.Count == 0 ? 100 : (int)Math.Round(items.Count(item => item.Status == MacroQaStatus.Pass) * 100.0 / items.Count);
        var summary = score >= 90
            ? "QA temiz: profil canli test icin hazir."
            : score >= 70
                ? "QA orta: uyarilari tamamlayip canli teste gec."
                : "QA riskli: hedef, preset ve performans kontrollerini tamamla.";

        return new MacroQaReport(DateTimeOffset.Now, score, summary, items);
    }

    public static IReadOnlyList<AppProfile> CreateTestProfiles()
    {
        return GameModuleCatalog.Modules.Select(CreateTestProfile).ToList();
    }

    public static string BuildReportText(MacroQaReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("BabeMacro QA report");
        builder.AppendLine($"Created: {report.CreatedAt:O}");
        builder.AppendLine($"Score: {report.Score}/100");
        builder.AppendLine(report.Summary);
        foreach (var item in report.Items)
        {
            builder.AppendLine($"{item.Status}\t{item.Scope}\t{item.Message}\t{item.Action}");
        }

        return builder.ToString();
    }

    private static AppProfile CreateTestProfile(GameModuleDefinition module)
    {
        var profile = new AppProfile
        {
            Name = $"{module.ProfileName} QA",
            GameModuleId = module.Id,
            GameModuleName = module.DisplayName,
            UiPerformanceMode = UiPerformanceMode.Akici,
            SmartPerformanceEnabled = true,
            Clients = []
        };

        GameModuleProfileDefaults.Apply(profile, module, forceClientDefaults: true);
        profile.Clients.Clear();
        var presets = PresetLibraryService.GetPresets(module).Take(3).ToList();
        for (var index = 0; index < Math.Max(1, presets.Count); index++)
        {
            var source = presets.Count > 0 ? presets[index].Client : ClientProfile.CreateDefault(index + 1);
            var client = CloneClient(source);
            client.Index = index + 1;
            client.Name = $"{module.ShortName} QA {index + 1}";
            client.IsEnabled = index == 0;
            client.Target.RootHwnd = 0;
            client.Target.RenderHwnd = 0;
            profile.Clients.Add(client);
        }

        profile.ClientTemplate = CloneClient(profile.Clients[0]);
        return profile;
    }

    private static ClientProfile CloneClient(ClientProfile source)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(source, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });
        return System.Text.Json.JsonSerializer.Deserialize<ClientProfile>(json, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        }) ?? ClientProfile.CreateDefault(source.Index);
    }

    private static void Add(List<MacroQaItem> items, string scope, bool passed, string message, string action)
    {
        items.Add(new MacroQaItem(scope, passed ? MacroQaStatus.Pass : MacroQaStatus.Warn, message, passed ? "Tamam" : action));
    }
}

public sealed record MacroQaReport(DateTimeOffset CreatedAt, int Score, string Summary, IReadOnlyList<MacroQaItem> Items);

public sealed record MacroQaItem(string Scope, MacroQaStatus Status, string Message, string Action);

public enum MacroQaStatus
{
    Pass,
    Warn,
    Fail
}
