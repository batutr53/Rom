using BabeMacro.Core.Automation;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public static class ProfileTemplateCatalogService
{
    public static IReadOnlyList<ProfileTemplateItem> GetTemplates()
    {
        return
        [
            Create("rise-farm-3-client", "Rise 3 Client Farm", "Rise Mobile icin 2 farm + 1 support baslangic profili.", "rise-online-mobile", AutoAttackPreset.LowCpuFarm, 3),
            Create("knight-archer-support", "Knight Archer + Support", "Knight Archer 3-5 farm ve priest support temel profili.", "knight-online", AutoAttackPreset.RogueArcherFarm, 2),
            Create("generic-calibration-pack", "Genel Kalibrasyon Paketi", "Yeni oyun icin hedef, HP/MP ve OCR alanlarini test etmeye uygun profil.", "generic-mmorpg", AutoAttackPreset.Custom, 1)
        ];
    }

    public static ProfileTemplateItem? FindForModule(GameModuleDefinition module)
    {
        return GetTemplates().FirstOrDefault(item => string.Equals(item.ModuleId, module.Id, StringComparison.OrdinalIgnoreCase))
            ?? GetTemplates().FirstOrDefault(item => string.Equals(item.ModuleId, "generic-mmorpg", StringComparison.OrdinalIgnoreCase));
    }

    private static ProfileTemplateItem Create(string id, string name, string description, string moduleId, AutoAttackPreset preset, int clients)
    {
        var module = GameModuleCatalog.Modules.First(item => string.Equals(item.Id, moduleId, StringComparison.OrdinalIgnoreCase));
        var profile = new AppProfile
        {
            Name = name,
            GameModuleId = module.Id,
            GameModuleName = module.DisplayName,
            UiPerformanceMode = clients > 2 ? UiPerformanceMode.Akici : UiPerformanceMode.Dengeli,
            SmartPerformanceEnabled = true,
            Clients = []
        };
        GameModuleProfileDefaults.Apply(profile, module, forceClientDefaults: true);
        profile.Clients.Clear();

        for (var index = 1; index <= clients; index++)
        {
            var client = ClientProfile.CreateDefault(index);
            client.Name = index == 1 ? $"{module.ShortName} Main" : index == clients && clients > 1 ? $"{module.ShortName} Support" : $"{module.ShortName} Farm {index}";
            client.GroupName = index == clients && clients > 1 ? "Support" : "Farm";
            client.IsEnabled = index == 1;
            client.PerformanceMode = clients > 2 ? ClientPerformanceMode.DusukYuk : ClientPerformanceMode.Dengeli;
            if (preset != AutoAttackPreset.Custom && AutoAttackPresetFactory.Create(preset) is { } autoAttack)
            {
                client.AutoAttack = autoAttack;
            }

            GameModuleProfileDefaults.ApplyClientDefaults(client, module);
            profile.Clients.Add(client);
        }

        profile.ClientTemplate = CloneClient(profile.Clients[0]);
        return new ProfileTemplateItem(id, name, description, module.Id, module.DisplayName, profile);
    }

    private static ClientProfile CloneClient(ClientProfile source)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(source);
        return System.Text.Json.JsonSerializer.Deserialize<ClientProfile>(json) ?? ClientProfile.CreateDefault(source.Index);
    }
}

public sealed record ProfileTemplateItem(
    string Id,
    string Name,
    string Description,
    string ModuleId,
    string ModuleName,
    AppProfile Profile);
