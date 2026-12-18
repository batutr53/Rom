namespace BabeMacro.Core.Models;

public sealed class AppProfile
{
    public string Name { get; set; } = "Default";
    public string GameModuleId { get; set; } = "rise-online-mobile";
    public string GameModuleName { get; set; } = "Rise Online Mobile";
    public GameModuleProfileSettings GameModule { get; set; } = new();
    public UiPerformanceMode UiPerformanceMode { get; set; } = UiPerformanceMode.Dengeli;
    public bool SmartPerformanceEnabled { get; set; } = true;
    public bool DebugEnabled { get; set; }
    public ClientProfile? ClientTemplate { get; set; }
    public List<ClientGroupSettings> ClientGroups { get; set; } =
    [
        new() { Name = "Farm", Notes = "Farm clientlari" },
        new() { Name = "Support", Notes = "Heal/buff clientlari" },
        new() { Name = "Test", Notes = "Deneme ve kalibrasyon" }
    ];
    public List<ClientProfile> Clients { get; set; } = Enumerable.Range(1, 3)
        .Select(ClientProfile.CreateDefault)
        .ToList();

    // Legacy app-level party settings are kept only for migration from older profiles.
    public PartyHealSettings PartyHeal { get; set; } = new();
    public PartyBuffSettings PartyBuff { get; set; } = new();
}

public sealed class ClientGroupSettings
{
    public string Name { get; set; } = "Farm";
    public string Notes { get; set; } = string.Empty;
}

public sealed class GameModuleProfileSettings
{
    public int DefaultsVersion { get; set; }
    public string ModuleKind { get; set; } = "RiseOnlineMobile";
    public string RecommendedInputMode { get; set; } = InputDispatchMode.PostMessage.ToString();
    public List<string> WindowTitleKeywords { get; set; } = [];
    public List<string> ProcessKeywords { get; set; } = [];
    public AutoAttackPreset DefaultPreset { get; set; } = AutoAttackPreset.LowCpuFarm;
    public string Notes { get; set; } = string.Empty;
}

public sealed class ClientProfile
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public string GroupName { get; set; } = "Farm";
    public bool IsEnabled { get; set; }
    public ClientPerformanceMode PerformanceMode { get; set; } = ClientPerformanceMode.Dengeli;
    public WindowTargetSnapshot Target { get; set; } = new();
    public BarWatcherSettings Hp { get; set; } = BarWatcherSettings.CreateHpDefault();
    public BarWatcherSettings Mp { get; set; } = BarWatcherSettings.CreateMpDefault();
    public List<MacroSlotSettings> MacroSlots { get; set; } = [];
    public List<ClickSlotSettings> ClickSlots { get; set; } = [];
    public AutoAttackSettings AutoAttack { get; set; } = new();
    public PartyHealSettings PartyHeal { get; set; } = new();
    public PartyBuffSettings PartyBuff { get; set; } = new();
    public CaptchaGuardSettings CaptchaGuard { get; set; } = CaptchaGuardSettings.CreateDefault();
    public ClientAlertSettings Alerts { get; set; } = ClientAlertSettings.CreateDefault();
    public ClientRuntimeStats Stats { get; set; } = new();

    public static ClientProfile CreateDefault(int index)
    {
        var target = new WindowTargetSnapshot();
        return new ClientProfile
        {
            Index = index,
            Name = $"Client {index}",
            GroupName = index == 1 ? "Farm" : index == 2 ? "Support" : "Test",
            Target = target,
            MacroSlots = Enumerable.Range(1, 8).Select(MacroSlotSettings.CreateDefault).ToList(),
            AutoAttack = CreateDefaultAutoAttack(),
            CaptchaGuard = CaptchaGuardSettings.CreateDefault(),
            ClickSlots =
            [
                new ClickSlotSettings { Name = "Y", PeriodMs = 1000 },
                new ClickSlotSettings { Name = "Extra1", PeriodMs = 1500 },
                new ClickSlotSettings { Name = "Extra2", PeriodMs = 2000 },
                new ClickSlotSettings { Name = "Extra3", PeriodMs = 2500 }
            ],
            PartyHeal = new PartyHealSettings { Target = target },
            PartyBuff = new PartyBuffSettings { Target = target },
            Alerts = ClientAlertSettings.CreateDefault()
        };
    }

    private static AutoAttackSettings CreateDefaultAutoAttack() => new()
    {
        TargetAcquireKey = "Z",
        BasicAttackKey = "R",
        TargetRefreshIntervalMs = 1500,
        AttackTickMs = 100,
        Skills =
        [
            new AttackSkillSettings { Name = "Skill 1", Key = "1", CooldownMs = 1000, CastMs = 0, Priority = 100 },
            new AttackSkillSettings { Name = "Skill 2", Key = "2", CooldownMs = 1500, CastMs = 0, Priority = 90 }
        ]
    };
}

public sealed class CaptchaGuardSettings
{
    public bool IsEnabled { get; set; }
    public ClientRect Area { get; set; } = ClientRect.Empty;
    public int ScanIntervalMs { get; set; } = 1500;
    public int MinimumTextLength { get; set; } = 3;
    public bool BringTargetToFront { get; set; } = true;
    public string Keywords { get; set; } = "uyari;mekanik;gorev;islem;sonuc;cevap;kod;code;input;confirm";

    public static CaptchaGuardSettings CreateDefault() => new();
}

public sealed class ClientAlertSettings
{
    public bool BeepOnGuard { get; set; } = true;
    public bool BeepOnCriticalHp { get; set; }
    public int CriticalHpPercent { get; set; } = 25;
    public int RepeatIntervalMs { get; set; } = 5000;

    public static ClientAlertSettings CreateDefault() => new();
}

public sealed class WindowTargetSnapshot
{
    public long RootHwnd { get; set; }
    public long RenderHwnd { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public int ProcessId { get; set; }
    public int ClientWidth { get; set; }
    public int ClientHeight { get; set; }

    public bool HasTarget => RootHwnd != 0 && RenderHwnd != 0;

    public void Update(WindowTarget target)
    {
        RootHwnd = target.RootHwnd.ToInt64();
        RenderHwnd = target.RenderHwnd.ToInt64();
        Title = target.Title;
        ProcessName = target.ProcessName;
        ProcessId = target.ProcessId;
        ClientWidth = target.ClientSize.Width;
        ClientHeight = target.ClientSize.Height;
    }
}

public sealed class BarWatcherSettings
{
    public string Name { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public ClientRect Area { get; set; } = new(10, 10, 160, 8);
    public int ThresholdPercent { get; set; } = 70;
    public int HysteresisPercent { get; set; } = 5;
    public double Tolerance { get; set; } = 48;
    public int CooldownMs { get; set; } = 1200;
    public string Key { get; set; } = "F1";
    public RgbColor FullColor { get; set; } = new(190, 40, 40);
    public RgbColor EmptyColor { get; set; } = new(45, 45, 45);
    public BarTriggerMode TriggerMode { get; set; } = BarTriggerMode.ThresholdPixelColor;

    public static BarWatcherSettings CreateHpDefault() => new()
    {
        Name = "HP",
        Key = "F1",
        FullColor = new RgbColor(190, 40, 40),
        EmptyColor = new RgbColor(45, 30, 30),
        ThresholdPercent = 79
    };

    public static BarWatcherSettings CreateMpDefault() => new()
    {
        Name = "MP",
        Key = "F2",
        Area = new ClientRect(10, 24, 160, 8),
        FullColor = new RgbColor(45, 90, 210),
        EmptyColor = new RgbColor(30, 35, 55),
        ThresholdPercent = 30
    };
}

public sealed class MacroSlotSettings
{
    public int Order { get; set; }
    public bool IsEnabled { get; set; }
    public string Key { get; set; } = "1";
    public double IntervalSeconds { get; set; } = 1.5;

    public static MacroSlotSettings CreateDefault(int order) => new()
    {
        Order = order,
        Key = order <= 8 ? order.ToString() : "1",
        IntervalSeconds = order
    };
}

public sealed class ClickSlotSettings
{
    public string Name { get; set; } = "Click";
    public bool IsEnabled { get; set; }
    public ClientPoint Point { get; set; } = ClientPoint.Empty;
    public int PeriodMs { get; set; } = 1000;
}

public sealed class ClientRuntimeStats
{
    public bool IsRunning { get; set; }
    public double LastHpPercent { get; set; }
    public double LastMpPercent { get; set; }
    public RgbColor LastSampleColor { get; set; }
    public string LastTargetName { get; set; } = string.Empty;
    public DateTimeOffset LastInputAt { get; set; }
    public string LastInputText { get; set; } = string.Empty;
    public int LastLoopMs { get; set; }
    public int ConsecutiveTargetMisses { get; set; }
    public string LastError { get; set; } = string.Empty;
    public string LastMessage { get; set; } = "Bosta";
    public bool CaptchaDetected { get; set; }
    public string LastCaptchaText { get; set; } = string.Empty;
    public DateTimeOffset? CaptchaDetectedAt { get; set; }
    public int LastCaptureMs { get; set; }
    public int LastOcrMs { get; set; }
    public int LastInputQueueMs { get; set; }
    public int TotalInputsSent { get; set; }
    public DateTimeOffset LastTargetSeenAt { get; set; }
}

public enum BarTriggerMode
{
    FillPercent,
    ThresholdPixelColor
}

public enum InputDispatchMode
{
    PostMessage,
    SendMessage,
    ForegroundSendInput
}

public enum ClientPerformanceMode
{
    DusukYuk,
    Dengeli,
    HizliTepki
}

public enum UiPerformanceMode
{
    Akici,
    Dengeli,
    DetayliIzleme
}

public enum ClientPerformancePreset
{
    CokluClient,
    DengeliFarm,
    HizliTepki,
    DetayliTest
}

public enum MonitorClientFilter
{
    TumClientlar,
    Calisanlar,
    Aktifler,
    Hatalilar,
    Kritikler,
    GuardBekleyenler
}
