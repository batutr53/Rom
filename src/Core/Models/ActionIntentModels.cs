using System.Text.Json.Serialization;

namespace BabeMacro.Core.Models;

public enum ActionIntentType
{
    None,
    UseSelfHpPotion,
    UseSelfMpPotion,
    SelectPartyMember,
    CastHeal,
    CastEmergencyHeal,
    CastBuff,
    AcquireTarget,
    BasicAttack,
    CastAttackSkill,
    Reposition,
    Pause,
    Stop
}

public sealed class ActionIntent
{
    public ActionIntentType Type { get; init; }
    public int Priority { get; init; }
    public string ActionId { get; init; } = string.Empty;
    public string Key { get; init; } = string.Empty;
    public int CastMs { get; init; }
    public int CooldownMs { get; init; }
    public string Reason { get; init; } = string.Empty;
    public bool InterruptsCast { get; init; }

    public static ActionIntent None { get; } = new();
}

public sealed class AutoAttackSettings
{
    public bool IsEnabled { get; set; }
    public AutoAttackExecutionMode ExecutionMode { get; set; } = AutoAttackExecutionMode.Combo;
    public bool IsTargetAcquireEnabled { get; set; } = true;
    public bool IsOcrEnabled { get; set; }
    public ClientRect TargetNameArea { get; set; } = new(300, 80, 220, 28);
    public int OcrIntervalMs { get; set; } = 350;
    public string TargetAcquireKey { get; set; } = "Z";
    public string BasicAttackKey { get; set; } = "R";
    public int TargetRefreshIntervalMs { get; set; } = 1500;
    public int AttackTickMs { get; set; } = 100;
    public int BasicAttackRandomJitterMs { get; set; }
    public List<AttackSkillSettings> Skills { get; set; } = [];
    public List<TargetMobSettings> TargetMobs { get; set; } = [];

    [JsonIgnore]
    public DateTimeOffset? BasicAttackNextDueAt { get; set; }
}

public enum AutoAttackExecutionMode
{
    Sirali,
    Combo
}

public sealed class AttackSkillSettings
{
    public string Name { get; set; } = string.Empty;
    public string Key { get; set; } = "1";
    public bool IsEnabled { get; set; }
    public int CooldownMs { get; set; } = 6000;
    public int RandomJitterMs { get; set; }
    public int CastMs { get; set; } = 800;
    public int Priority { get; set; } = 100;
    public bool RequiresTarget { get; set; } = true;

    [JsonIgnore]
    public DateTimeOffset? NextDueAt { get; set; }

    [JsonIgnore]
    public DateTimeOffset? LastExecutedAt { get; set; }
}

public sealed class TargetMobSettings
{
    public bool IsEnabled { get; set; } = true;
    public string Name { get; set; } = string.Empty;
}
