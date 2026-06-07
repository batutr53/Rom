namespace BabeMacro.Core.Models;

public sealed class MacroSnapshot
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public SelfStatus Self { get; init; } = new();
    public IReadOnlyList<PartyMemberStatus> PartyMembers { get; init; } = [];
    public TargetStatus Target { get; init; } = new();
    public BuffStatus Buffs { get; init; } = new();
    public CooldownStatus Cooldowns { get; init; } = new();
    public WindowStatus Window { get; init; } = new();
    public FaultStatus Faults { get; init; } = new();
}

public sealed class SelfStatus
{
    public int HpPercent { get; init; }
    public int MpPercent { get; init; }
    public bool IsDead { get; init; }
    public bool IsCasting { get; init; }
    public bool IsMoving { get; init; }
    public bool IsInCombat { get; init; }
}

public sealed class PartyMemberStatus
{
    public int SlotIndex { get; init; }
    public string Name { get; init; } = string.Empty;
    public int HpPercent { get; init; }
    public bool IsDead { get; init; }
    public bool IsVisible { get; init; } = true;
    public bool NeedsHeal { get; init; }
    public bool NeedsBuff { get; init; }
    public PartyRole Role { get; init; } = PartyRole.Dps;
}

public sealed class TargetStatus
{
    public bool Exists { get; init; }
    public bool IsValid { get; init; }
    public bool IsInRange { get; init; }
    public bool IsTooFar { get; init; }
    public string Name { get; init; } = string.Empty;
    public int HpPercent { get; init; }
}

public sealed class BuffStatus
{
    public IReadOnlyDictionary<string, TimeSpan> Remaining { get; init; } = new Dictionary<string, TimeSpan>();
}

public sealed class CooldownStatus
{
    public IReadOnlyDictionary<string, TimeSpan> Remaining { get; init; } = new Dictionary<string, TimeSpan>();
}

public sealed class WindowStatus
{
    public bool IsBound { get; init; }
    public bool IsAvailable { get; init; }
    public string Title { get; init; } = string.Empty;
}

public sealed class FaultStatus
{
    public bool HasFault { get; init; }
    public string Message { get; init; } = string.Empty;
}

public enum PartyRole
{
    Tank,
    Healer,
    Self,
    Dps,
    Support
}

public enum MacroState
{
    Idle,
    Scanning,
    SelfSustain,
    PartyHeal,
    PartyBuff,
    AcquireTarget,
    Attack,
    Reposition,
    Recover,
    Paused,
    Error
}

public enum AttackState
{
    NoTarget,
    TargetAcquired,
    TargetInvalid,
    TargetTooFar,
    Attacking,
    WaitingCooldown,
    Reacquiring
}
