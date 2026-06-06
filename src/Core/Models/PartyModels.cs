namespace Rom.Core.Models;

public sealed class PartyHealSettings
{
    public bool IsEnabled { get; set; }
    public WindowTargetSnapshot Target { get; set; } = new();
    public string HealKey { get; set; } = "F1";
    public int GlobalThresholdPercent { get; set; } = 80;
    public int ScanIntervalMs { get; set; } = 120;
    public int SelectionDelayMs { get; set; } = 140;
    public int HealCooldownMs { get; set; } = 650;
    public int GlobalPauseBetweenActionsMs { get; set; } = 80;
    public int HysteresisPercent { get; set; } = 5;
    public List<PartyMemberHealSettings> Members { get; set; } = PartyMemberHealSettings.CreateDefaults();
}

public sealed class PartyMemberHealSettings
{
    private static readonly string[] DefaultKeys = ["Q", "W", "E", "R", "T", "Y", "U", "I"];

    public int Index { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string SelectKey { get; set; } = "Q";
    public ClientRect Area { get; set; } = new(20, 20, 120, 8);
    public RgbColor ReferenceColor { get; set; } = new(190, 40, 40);
    public double ColorTolerance { get; set; } = 48;
    public int ThresholdPercent { get; set; }
    public int MinRepeatHealDelayMs { get; set; } = 900;

    public static List<PartyMemberHealSettings> CreateDefaults()
    {
        return Enumerable.Range(1, 8)
            .Select(index => new PartyMemberHealSettings
            {
                Index = index,
                SelectKey = DefaultKeys[index - 1],
                Area = new ClientRect(20, 18 + ((index - 1) * 18), 120, 8)
            })
            .ToList();
    }
}

public sealed class PartyMemberHpStatus
{
    public int Index { get; set; }
    public int CurrentHpPercent { get; set; }
    public bool IsBelowThreshold { get; set; }
    public DateTimeOffset? LastHealAt { get; set; }
    public string Status { get; set; } = "Bekliyor";
}

public sealed class PartyBuffSettings
{
    public bool IsEnabled { get; set; }
    public WindowTargetSnapshot Target { get; set; } = new();
    public string BuffKey { get; set; } = "6";
    public string AcKey { get; set; } = "1";
    public int IntervalSeconds { get; set; } = 30;
    public int SelectionDelayMs { get; set; } = 140;
    public int BuffCastDelayMs { get; set; } = 2500;
    public int AcCastDelayMs { get; set; } = 2500;
    public int GlobalPauseBetweenMembersMs { get; set; } = 80;
    public PartyBuffMode Mode { get; set; } = PartyBuffMode.BuffAndAc;
    public List<PartyBuffMemberSettings> Members { get; set; } = PartyBuffMemberSettings.CreateDefaults();
}

public sealed class PartyBuffMemberSettings
{
    private static readonly string[] DefaultKeys = ["Q", "W", "E", "R", "T", "Y", "U", "I"];

    public int Index { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string SelectKey { get; set; } = "Q";

    public static List<PartyBuffMemberSettings> CreateDefaults()
    {
        return Enumerable.Range(1, 8)
            .Select(index => new PartyBuffMemberSettings
            {
                Index = index,
                SelectKey = DefaultKeys[index - 1]
            })
            .ToList();
    }
}

public sealed class PartyBuffStatus
{
    public int Index { get; set; }
    public DateTimeOffset? LastBuffAt { get; set; }
    public DateTimeOffset? LastAcAt { get; set; }
    public string Status { get; set; } = "Bekliyor";
}

public enum PartyBuffMode
{
    BuffAndAc,
    OnlyBuff,
    OnlyAc
}

public enum InputActionPriority
{
    High,
    Normal,
    Low
}
