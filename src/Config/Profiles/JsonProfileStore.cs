using System.Text.Json;
using System.Text.Json.Serialization;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;

namespace BabeMacro.Config.Profiles;

public sealed class JsonProfileStore : IProfileStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonProfileStore()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BabeMacro", "profiles"))
    {
    }

    public JsonProfileStore(string profilesDirectory)
    {
        ProfilesDirectory = profilesDirectory;
    }

    public string ProfilesDirectory { get; }

    public async Task<AppProfile> LoadAsync(string profileName, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(ProfilesDirectory);
        var path = GetPath(profileName);
        if (!File.Exists(path))
        {
            var profile = new AppProfile { Name = profileName };
            await SaveAsync(profile, cancellationToken).ConfigureAwait(false);
            return profile;
        }

        AppProfile result;
        try
        {
            result = await LoadFromPathAsync(path, profileName, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            var backupPath = $"{path}.bak";
            if (File.Exists(backupPath))
            {
                BackupCorruptProfile(path);
                result = await LoadFromPathAsync(backupPath, profileName, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                BackupCorruptProfile(path);
                result = new AppProfile { Name = profileName };
                await SaveAsync(result, cancellationToken).ConfigureAwait(false);
            }
        }

        EnsureMinimumClients(result);
        return result;
    }

    public async Task SaveAsync(AppProfile profile, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(ProfilesDirectory);
        EnsureMinimumClients(profile);
        var path = GetPath(profile.Name);
        var tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
        var backupPath = $"{path}.bak";

        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, profile, SerializerOptions, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            if (File.Exists(path))
            {
                File.Copy(path, backupPath, overwrite: true);
            }

            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private string GetPath(string profileName)
    {
        var safeName = string.Join("_", profileName.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        return Path.Combine(ProfilesDirectory, $"{safeName}.json");
    }

    private static async Task<AppProfile> LoadFromPathAsync(string path, string profileName, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var loaded = await JsonSerializer.DeserializeAsync<AppProfile>(stream, SerializerOptions, cancellationToken)
            .ConfigureAwait(false);
        return loaded ?? new AppProfile { Name = profileName };
    }

    private static void BackupCorruptProfile(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        var directory = Path.GetDirectoryName(path) ?? AppContext.BaseDirectory;
        var name = Path.GetFileNameWithoutExtension(path);
        var corruptPath = Path.Combine(directory, $"{name}.corrupt-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.json");
        File.Move(path, corruptPath, overwrite: true);
    }

    private static void EnsureMinimumClients(AppProfile profile)
    {
        profile.Clients ??= [];
        profile.ClientGroups ??= [];
        EnsureClientGroups(profile);
        profile.PartyHeal ??= new PartyHealSettings();
        profile.PartyBuff ??= new PartyBuffSettings();
        if (profile.ClientTemplate is not null)
        {
            EnsureClientDefaults(profile.ClientTemplate);
        }

        for (var index = profile.Clients.Count + 1; index <= 3; index++)
        {
            profile.Clients.Add(ClientProfile.CreateDefault(index));
        }

        foreach (var client in profile.Clients)
        {
            if (string.Equals(client.Name, $"Istemci {client.Index}", StringComparison.OrdinalIgnoreCase))
            {
                client.Name = $"Client {client.Index}";
            }

            EnsureClientDefaults(client);
            EnsureCaptchaGuard(client.CaptchaGuard);
            EnsureAlerts(client.Alerts);

            if (client.MacroSlots.Count == 0)
            {
                client.MacroSlots = Enumerable.Range(1, 8).Select(MacroSlotSettings.CreateDefault).ToList();
            }

            if (client.ClickSlots.Count == 0)
            {
                client.ClickSlots =
                [
                    new ClickSlotSettings { Name = "Y", PeriodMs = 1000 },
                    new ClickSlotSettings { Name = "Extra1", PeriodMs = 1500 },
                    new ClickSlotSettings { Name = "Extra2", PeriodMs = 2000 },
                    new ClickSlotSettings { Name = "Extra3", PeriodMs = 2500 }
                ];
            }

            EnsureAutoAttack(client.AutoAttack);

            if (NeedsHealMigration(client.PartyHeal))
            {
                CopyPartyHeal(profile.PartyHeal, client.PartyHeal);
                client.PartyHeal.Target = client.Target;
            }

            if (NeedsBuffMigration(client.PartyBuff))
            {
                CopyPartyBuff(profile.PartyBuff, client.PartyBuff);
                client.PartyBuff.Target = client.Target;
            }

            client.PartyHeal.Members ??= PartyMemberHealSettings.CreateDefaults();
            client.PartyBuff.Members ??= PartyBuffMemberSettings.CreateDefaults();
            ClearLegacyDefaultPartyHealMembers(client.PartyHeal);
            ClearLegacyDefaultPartyBuffMembers(client.PartyBuff);
            EnsurePartyHealMembers(client.PartyHeal);
            EnsurePartyBuffMembers(client.PartyBuff);
        }
    }

    private static void EnsureClientDefaults(ClientProfile client)
    {
        client.Name = string.IsNullOrWhiteSpace(client.Name) ? $"Client {Math.Max(1, client.Index)}" : client.Name;
        client.Index = client.Index <= 0 ? 1 : client.Index;
        client.Target ??= new WindowTargetSnapshot();
        if (string.IsNullOrWhiteSpace(client.GroupName))
        {
            client.GroupName = ResolveDefaultGroupName(client.Index);
        }

        client.Hp ??= BarWatcherSettings.CreateHpDefault();
        client.Mp ??= BarWatcherSettings.CreateMpDefault();
        client.AutoAttack ??= new AutoAttackSettings();
        client.PartyHeal ??= new PartyHealSettings();
        client.PartyBuff ??= new PartyBuffSettings();
        client.CaptchaGuard ??= CaptchaGuardSettings.CreateDefault();
        client.Alerts ??= ClientAlertSettings.CreateDefault();
        client.MacroSlots ??= [];
        client.ClickSlots ??= [];
        client.PartyHeal.Target = client.Target;
        client.PartyBuff.Target = client.Target;
    }

    private static void EnsureClientGroups(AppProfile profile)
    {
        var defaults = new[]
        {
            new ClientGroupSettings { Name = "Farm", Notes = "Farm clientlari" },
            new ClientGroupSettings { Name = "Support", Notes = "Heal/buff clientlari" },
            new ClientGroupSettings { Name = "Test", Notes = "Deneme ve kalibrasyon" }
        };

        foreach (var item in defaults)
        {
            if (profile.ClientGroups.All(group => !string.Equals(group.Name, item.Name, StringComparison.OrdinalIgnoreCase)))
            {
                profile.ClientGroups.Add(item);
            }
        }
    }

    private static string ResolveDefaultGroupName(int index)
    {
        return index switch
        {
            2 => "Support",
            3 => "Test",
            _ => "Farm"
        };
    }

    private static void EnsureAutoAttack(AutoAttackSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.TargetAcquireKey))
        {
            settings.TargetAcquireKey = "Z";
        }

        if (string.IsNullOrWhiteSpace(settings.BasicAttackKey))
        {
            settings.BasicAttackKey = "R";
        }

        settings.TargetRefreshIntervalMs = Math.Max(100, settings.TargetRefreshIntervalMs);
        settings.AttackTickMs = Math.Max(50, settings.AttackTickMs);
        settings.TargetAcquireBurstCount = Math.Clamp(settings.TargetAcquireBurstCount <= 0 ? 1 : settings.TargetAcquireBurstCount, 1, 5);
        settings.TargetAcquireBurstDelayMs = Math.Clamp(settings.TargetAcquireBurstDelayMs <= 0 ? 60 : settings.TargetAcquireBurstDelayMs, 20, 500);
        settings.BasicAttackBurstCount = Math.Clamp(settings.BasicAttackBurstCount <= 0 ? 1 : settings.BasicAttackBurstCount, 1, 8);
        settings.BasicAttackBurstDelayMs = Math.Clamp(settings.BasicAttackBurstDelayMs <= 0 ? 35 : settings.BasicAttackBurstDelayMs, 20, 500);
        settings.BasicAttackRandomJitterMs = Math.Max(0, settings.BasicAttackRandomJitterMs);
        settings.SkillGlobalDelayMs = Math.Clamp(settings.SkillGlobalDelayMs <= 0 ? 120 : settings.SkillGlobalDelayMs, 0, 3000);
        settings.OcrIntervalMs = Math.Max(100, settings.OcrIntervalMs);
        if (settings.TargetNameArea.IsEmpty)
        {
            settings.TargetNameArea = new ClientRect(300, 80, 220, 28);
        }
        settings.TargetMobs ??= [];
        settings.Skills ??= [];

        if (settings.Skills.Count == 0)
        {
            settings.Skills.Add(new AttackSkillSettings { Name = "Skill 1", Key = "1", CooldownMs = 1000, CastMs = 0, Priority = 100 });
            settings.Skills.Add(new AttackSkillSettings { Name = "Skill 2", Key = "2", CooldownMs = 1500, CastMs = 0, Priority = 90 });
        }

        foreach (var skill in settings.Skills)
        {
            if (string.IsNullOrWhiteSpace(skill.Name))
            {
                skill.Name = $"Skill {settings.Skills.IndexOf(skill) + 1}";
            }

            if (string.IsNullOrWhiteSpace(skill.Key))
            {
                skill.Key = "1";
            }

            skill.CooldownMs = Math.Max(50, skill.CooldownMs);
            skill.RandomJitterMs = Math.Max(0, skill.RandomJitterMs);
            skill.Priority = Math.Clamp(skill.Priority, 1, 1000);
        }
    }

    private static void EnsureCaptchaGuard(CaptchaGuardSettings settings)
    {
        settings.ScanIntervalMs = Math.Clamp(settings.ScanIntervalMs <= 0 ? 1500 : settings.ScanIntervalMs, 500, 10000);
        settings.MinimumTextLength = Math.Clamp(settings.MinimumTextLength <= 0 ? 3 : settings.MinimumTextLength, 1, 32);
        if (string.IsNullOrWhiteSpace(settings.Keywords)
            || string.Equals(settings.Keywords, "captcha;dogrulama;guvenlik;robot;insan;verification;security;human;code;kod", StringComparison.OrdinalIgnoreCase)
            || string.Equals(settings.Keywords, "uyari;mekanik;dogrulama;guvenlik;robot;insan;verification;security;human;code;kod", StringComparison.OrdinalIgnoreCase))
        {
            settings.Keywords = CaptchaGuardSettings.CreateDefault().Keywords;
        }
    }

    private static void EnsureAlerts(ClientAlertSettings settings)
    {
        settings.CriticalHpPercent = Math.Clamp(settings.CriticalHpPercent <= 0 ? 25 : settings.CriticalHpPercent, 1, 99);
        settings.RepeatIntervalMs = Math.Clamp(settings.RepeatIntervalMs <= 0 ? 5000 : settings.RepeatIntervalMs, 1000, 60000);
    }

    private static bool NeedsHealMigration(PartyHealSettings settings)
    {
        return string.IsNullOrWhiteSpace(settings.HealKey) || settings.Members.Count == 0;
    }

    private static bool NeedsBuffMigration(PartyBuffSettings settings)
    {
        return (string.IsNullOrWhiteSpace(settings.BuffKey) && string.IsNullOrWhiteSpace(settings.AcKey)) || settings.Members.Count == 0;
    }

    private static void CopyPartyHeal(PartyHealSettings source, PartyHealSettings target)
    {
        target.IsEnabled = source.IsEnabled;
        target.HealKey = source.HealKey;
        target.GlobalThresholdPercent = source.GlobalThresholdPercent;
        target.ScanIntervalMs = source.ScanIntervalMs;
        target.SelectionDelayMs = source.SelectionDelayMs;
        target.HealCooldownMs = source.HealCooldownMs;
        target.GlobalPauseBetweenActionsMs = source.GlobalPauseBetweenActionsMs;
        target.HysteresisPercent = source.HysteresisPercent;
        target.Members = source.Members.Select(member => new PartyMemberHealSettings
        {
            Index = member.Index,
            IsEnabled = member.IsEnabled,
            SelectKey = member.SelectKey,
            Area = member.Area,
            ReferenceColor = member.ReferenceColor,
            ColorTolerance = member.ColorTolerance,
            ThresholdPercent = member.ThresholdPercent,
            MinRepeatHealDelayMs = member.MinRepeatHealDelayMs,
            Priority = member.Priority
        }).ToList();
    }

    private static void CopyPartyBuff(PartyBuffSettings source, PartyBuffSettings target)
    {
        target.IsEnabled = source.IsEnabled;
        target.BuffKey = source.BuffKey;
        target.AcKey = source.AcKey;
        target.IntervalSeconds = source.IntervalSeconds;
        target.CycleIntervalMinutes = source.CycleIntervalMinutes;
        target.SelectionDelayMs = source.SelectionDelayMs;
        target.BuffCastDelayMs = source.BuffCastDelayMs;
        target.AcCastDelayMs = source.AcCastDelayMs;
        target.GlobalPauseBetweenMembersMs = source.GlobalPauseBetweenMembersMs;
        target.Mode = source.Mode;
        target.Members = source.Members.Select(member => new PartyBuffMemberSettings
        {
            Index = member.Index,
            IsEnabled = member.IsEnabled,
            SelectKey = member.SelectKey
        }).ToList();
    }

    private static void EnsurePartyHealMembers(PartyHealSettings settings)
    {
        var defaults = PartyMemberHealSettings.CreateDefaults();
        for (var index = settings.Members.Count + 1; index <= 8; index++)
        {
            settings.Members.Add(defaults[index - 1]);
        }

        foreach (var member in settings.Members.Take(8))
        {
            if (string.IsNullOrWhiteSpace(member.SelectKey))
            {
                member.SelectKey = defaults[Math.Clamp(member.Index - 1, 0, 7)].SelectKey;
            }

            if (member.Priority == 0)
            {
                member.Priority = defaults[Math.Clamp(member.Index - 1, 0, 7)].Priority;
            }
        }
    }

    private static void ClearLegacyDefaultPartyHealMembers(PartyHealSettings settings)
    {
        var members = settings.Members.Take(8).ToList();
        if (members.Count == 0)
        {
            return;
        }

        var allLegacyEnabled = members.All(member => member.IsEnabled && IsDefaultSelectKey(member.Index, member.SelectKey));
        foreach (var member in members)
        {
            if (IsLegacyDefaultHealArea(member))
            {
                member.Area = ClientRect.Empty;
            }

            if (allLegacyEnabled)
            {
                member.IsEnabled = false;
            }
        }
    }

    private static void EnsurePartyBuffMembers(PartyBuffSettings settings)
    {
        if (settings.CycleIntervalMinutes <= 0)
        {
            settings.CycleIntervalMinutes = settings.IntervalSeconds > 0
                ? Math.Max(1, settings.IntervalSeconds / 60.0)
                : 15;
        }

        if (settings.BuffCastDelayMs <= 0 || settings.BuffCastDelayMs == 2500)
        {
            settings.BuffCastDelayMs = 3500;
        }

        if (settings.AcCastDelayMs <= 0 || settings.AcCastDelayMs == 2500)
        {
            settings.AcCastDelayMs = 3500;
        }

        var defaults = PartyBuffMemberSettings.CreateDefaults();
        for (var index = settings.Members.Count + 1; index <= 8; index++)
        {
            settings.Members.Add(defaults[index - 1]);
        }

        foreach (var member in settings.Members.Take(8))
        {
            if (string.IsNullOrWhiteSpace(member.SelectKey))
            {
                member.SelectKey = defaults[Math.Clamp(member.Index - 1, 0, 7)].SelectKey;
            }
        }
    }

    private static void ClearLegacyDefaultPartyBuffMembers(PartyBuffSettings settings)
    {
        var members = settings.Members.Take(8).ToList();
        if (members.Count == 0)
        {
            return;
        }

        if (members.All(member => member.IsEnabled && IsDefaultSelectKey(member.Index, member.SelectKey)))
        {
            foreach (var member in members)
            {
                member.IsEnabled = false;
            }
        }
    }

    private static bool IsDefaultSelectKey(int index, string key)
    {
        var defaults = PartyBuffMemberSettings.CreateDefaults();
        var safeIndex = Math.Clamp(index - 1, 0, defaults.Count - 1);
        return string.Equals(key, defaults[safeIndex].SelectKey, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLegacyDefaultHealArea(PartyMemberHealSettings member)
    {
        var expected = new ClientRect(20, 18 + ((Math.Clamp(member.Index, 1, 8) - 1) * 18), 120, 8);
        return member.Area == expected;
    }
}
