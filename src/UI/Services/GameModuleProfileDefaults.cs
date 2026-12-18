using BabeMacro.Core.Automation;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public static class GameModuleProfileDefaults
{
    public static void Apply(AppProfile profile, GameModuleDefinition module, bool forceClientDefaults)
    {
        profile.GameModule ??= new GameModuleProfileSettings();
        var shouldApplyClientDefaults = forceClientDefaults
            || profile.GameModule.DefaultsVersion < module.Defaults.Version
            || !string.Equals(profile.GameModule.ModuleKind, module.Defaults.ModuleKind, StringComparison.OrdinalIgnoreCase);

        profile.GameModuleId = module.Id;
        profile.GameModuleName = module.DisplayName;
        profile.GameModule.DefaultsVersion = module.Defaults.Version;
        profile.GameModule.ModuleKind = module.Defaults.ModuleKind;
        profile.GameModule.RecommendedInputMode = module.Defaults.RecommendedInputMode.ToString();
        profile.GameModule.DefaultPreset = module.Defaults.DefaultPreset;
        profile.GameModule.WindowTitleKeywords = module.Defaults.WindowTitleKeywords.ToList();
        profile.GameModule.ProcessKeywords = module.Defaults.ProcessKeywords.ToList();
        profile.GameModule.Notes = module.Defaults.Notes;

        profile.Clients ??= [];
        for (var index = profile.Clients.Count + 1; index <= 3; index++)
        {
            profile.Clients.Add(ClientProfile.CreateDefault(index));
            shouldApplyClientDefaults = true;
        }

        foreach (var client in profile.Clients)
        {
            EnsureClientShell(client);

            if (!shouldApplyClientDefaults && !LooksLikeBrandNewClient(client))
            {
                continue;
            }

            ApplyClientDefaults(client, module);
        }
    }

    public static void ApplyClientDefaults(ClientProfile client, GameModuleDefinition module)
    {
        var defaults = module.Defaults;
        client.Hp.Area = defaults.HpArea;
        client.Mp.Area = defaults.MpArea;
        client.AutoAttack.TargetAcquireKey = defaults.TargetAcquireKey;
        client.AutoAttack.BasicAttackKey = defaults.BasicAttackKey;
        client.AutoAttack.TargetNameArea = defaults.TargetNameArea;

        if (defaults.DefaultPreset is not AutoAttackPreset.Custom
            && AutoAttackPresetFactory.Create(defaults.DefaultPreset) is { } preset)
        {
            client.AutoAttack.Preset = preset.Preset;
            client.AutoAttack.ExecutionMode = preset.ExecutionMode;
            client.AutoAttack.IsTargetAcquireEnabled = preset.IsTargetAcquireEnabled;
            client.AutoAttack.TargetAcquireKey = preset.TargetAcquireKey;
            client.AutoAttack.TargetRefreshIntervalMs = preset.TargetRefreshIntervalMs;
            client.AutoAttack.TargetAcquireBurstCount = preset.TargetAcquireBurstCount;
            client.AutoAttack.TargetAcquireBurstDelayMs = preset.TargetAcquireBurstDelayMs;
            client.AutoAttack.BasicAttackKey = preset.BasicAttackKey;
            client.AutoAttack.AttackTickMs = preset.AttackTickMs;
            client.AutoAttack.BasicAttackBurstCount = preset.BasicAttackBurstCount;
            client.AutoAttack.BasicAttackBurstDelayMs = preset.BasicAttackBurstDelayMs;
            client.AutoAttack.BasicAttackRandomJitterMs = preset.BasicAttackRandomJitterMs;
            client.AutoAttack.SendBasicAttackAfterSkill = preset.SendBasicAttackAfterSkill;
            client.AutoAttack.SkillGlobalDelayMs = preset.SkillGlobalDelayMs;
            client.AutoAttack.Skills = preset.Skills;
            client.AutoAttack.TargetNameArea = defaults.TargetNameArea;
        }

        if (client.AutoAttack.TargetMobs.Count == 0)
        {
            client.AutoAttack.TargetMobs = defaults.StarterMobs
                .Select(name => new TargetMobSettings { Name = name, IsEnabled = false })
                .ToList();
        }
    }

    private static void EnsureClientShell(ClientProfile client)
    {
        client.Target ??= new WindowTargetSnapshot();
        client.Hp ??= BarWatcherSettings.CreateHpDefault();
        client.Mp ??= BarWatcherSettings.CreateMpDefault();
        client.AutoAttack ??= new AutoAttackSettings();
        client.AutoAttack.Skills ??= [];
        client.AutoAttack.TargetMobs ??= [];
        client.MacroSlots ??= Enumerable.Range(1, 8).Select(MacroSlotSettings.CreateDefault).ToList();
        client.ClickSlots ??= [];
        client.PartyHeal ??= new PartyHealSettings();
        client.PartyBuff ??= new PartyBuffSettings();
        client.CaptchaGuard ??= CaptchaGuardSettings.CreateDefault();
        client.Alerts ??= ClientAlertSettings.CreateDefault();
        client.PartyHeal.Target = client.Target;
        client.PartyBuff.Target = client.Target;
    }

    private static bool LooksLikeBrandNewClient(ClientProfile client)
    {
        return !client.IsEnabled
            && !client.Target.HasTarget
            && client.AutoAttack.Preset is AutoAttackPreset.Custom
            && client.AutoAttack.Skills.Count <= 2
            && client.AutoAttack.TargetMobs.Count == 0;
    }
}
