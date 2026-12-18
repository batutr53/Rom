using BabeMacro.Core.Automation;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public static class PresetLibraryService
{
    public static IReadOnlyList<PresetLibraryItem> GetPresets(GameModuleDefinition module)
    {
        var items = new List<PresetLibraryItem>
        {
            Create("rise-low-cpu-farm", "Rise Low CPU Farm", "Rise Mobile icin sakin Z/R ve dusuk yuk farm.", AutoAttackPreset.LowCpuFarm, "Farm"),
            Create("rise-ldplayer-balanced", "Rise LDPlayer Dengeli", "LDPlayer/MEmu icin dengeli OCR, Z/R ve farm ritmi.", AutoAttackPreset.WarriorFarm, "Farm"),
            Create("rise-bluestacks-fast", "Rise BlueStacks Hizli", "BlueStacks icin daha hizli tepki ve kisa hedef yenileme.", AutoAttackPreset.WarriorCombo, "Farm"),
            Create("rise-warrior-farm", "Rise Warrior Farm", "Warrior icin farm odakli skill dongusu.", AutoAttackPreset.WarriorFarm, "Farm"),
            Create("rise-priest-support", "Rise Priest Support", "Party heal/buff ile kullanilacak support baslangici.", AutoAttackPreset.PriestSupport, "Support"),
            Create("knight-archer-35", "Knight Archer 3-5", "Knight archer farm icin 3-5 preset.", AutoAttackPreset.RogueArcherFarm, "Farm"),
            Create("knight-archer-pk", "Knight Archer PK", "Archer icin daha hizli 3-5 ve burst odakli preset.", AutoAttackPreset.RogueArcherPk, "Test"),
            Create("knight-assassin-combo", "Knight Assassin Combo", "Assassin Spike/Thrust/Pierce akisi.", AutoAttackPreset.RogueAssassin, "Farm"),
            Create("knight-assassin-pk", "Knight Assassin PK", "Assassin PK icin dusuk gecikmeli burst ve combo akisi.", AutoAttackPreset.RogueAssassinPk, "Test"),
            Create("knight-mage-farm", "Knight Mage Farm", "Mage alan farm icin sirali ve uzun castli preset.", AutoAttackPreset.MageFarm, "Farm"),
            Create("knight-priest-support", "Knight Priest Support", "Priest heal/buff/debuff akisi icin support baslangici.", AutoAttackPreset.PriestSupport, "Support"),
            Create("generic-safe-farm", "Genel MMORPG Safe Farm", "Yeni oyunlarda baslangic icin yavas ve stabil ayar.", AutoAttackPreset.LowCpuFarm, "Test")
        };

        if (module.Id.Contains("knight", StringComparison.OrdinalIgnoreCase))
        {
            return items
                .Where(item => item.Id.StartsWith("knight-", StringComparison.OrdinalIgnoreCase) || item.Id.StartsWith("generic-", StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (module.Id.Contains("rise", StringComparison.OrdinalIgnoreCase))
        {
            return items
                .Where(item => item.Id.StartsWith("rise-", StringComparison.OrdinalIgnoreCase) || item.Id.StartsWith("generic-", StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return items;
    }

    private static PresetLibraryItem Create(string id, string name, string description, AutoAttackPreset preset, string groupName)
    {
        var client = ClientProfile.CreateDefault(1);
        client.Name = name;
        client.GroupName = groupName;
        client.IsEnabled = true;
        client.PerformanceMode = preset is AutoAttackPreset.LowCpuFarm ? ClientPerformanceMode.DusukYuk : ClientPerformanceMode.Dengeli;
        if (AutoAttackPresetFactory.Create(preset) is { } autoAttack)
        {
            client.AutoAttack = autoAttack;
        }

        if (id.Contains("bluestacks", StringComparison.OrdinalIgnoreCase)
            || id.Contains("-pk", StringComparison.OrdinalIgnoreCase))
        {
            client.PerformanceMode = ClientPerformanceMode.HizliTepki;
            client.AutoAttack.OcrIntervalMs = Math.Clamp(client.AutoAttack.OcrIntervalMs, 300, 800);
            client.AutoAttack.AttackTickMs = Math.Clamp(client.AutoAttack.AttackTickMs, 60, 120);
        }
        else if (id.Contains("ldplayer", StringComparison.OrdinalIgnoreCase))
        {
            client.PerformanceMode = ClientPerformanceMode.Dengeli;
            client.AutoAttack.OcrIntervalMs = Math.Clamp(client.AutoAttack.OcrIntervalMs, 700, 1200);
            client.AutoAttack.AttackTickMs = Math.Clamp(client.AutoAttack.AttackTickMs, 100, 180);
        }

        client.Hp.IsEnabled = true;
        client.Mp.IsEnabled = true;
        client.CaptchaGuard.IsEnabled = false;
        return new PresetLibraryItem(id, name, description, client, "Yerlesik", "1.8");
    }
}

public sealed record PresetLibraryItem(
    string Id,
    string Name,
    string Description,
    ClientProfile Client,
    string Source = "Yerlesik",
    string Version = "1.0",
    string ModuleId = "all",
    string Tags = "farm;stable",
    double Rating = 5.0,
    int Downloads = 0);
