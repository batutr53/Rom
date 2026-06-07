using BabeMacro.Core.Models;

namespace BabeMacro.Core.Automation;

public sealed class MacroStateMachine
{
    public MacroState Current { get; private set; } = MacroState.Idle;

    public MacroState Evaluate(MacroSnapshot snapshot)
    {
        Current = snapshot switch
        {
            { Faults.HasFault: true } => MacroState.Error,
            { Window.IsAvailable: false } => MacroState.Paused,
            { Self.IsDead: true } => MacroState.Recover,
            { Self.HpPercent: <= 0 } => MacroState.Scanning,
            { Self.HpPercent: <= 35 } => MacroState.SelfSustain,
            { Self.MpPercent: <= 20 } => MacroState.SelfSustain,
            _ when snapshot.PartyMembers.Any(member => member.NeedsHeal && member.IsVisible && !member.IsDead) => MacroState.PartyHeal,
            _ when snapshot.PartyMembers.Any(member => member.NeedsBuff && member.IsVisible && !member.IsDead) => MacroState.PartyBuff,
            { Target.Exists: false } => MacroState.AcquireTarget,
            { Target.IsValid: false } => MacroState.AcquireTarget,
            { Target.IsTooFar: true } => MacroState.Reposition,
            { Target.IsInRange: true } => MacroState.Attack,
            _ => MacroState.Idle
        };

        return Current;
    }
}
