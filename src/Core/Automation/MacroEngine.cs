using BabeMacro.Core.Models;

namespace BabeMacro.Core.Automation;

public sealed class MacroEngine
{
    private readonly CooldownManager _cooldowns = new();
    private readonly IntentResolver _resolver = new();
    private readonly MacroStateMachine _stateMachine = new();
    private readonly SafetyGuard _safetyGuard = new();
    private readonly AutoAttackPolicy _autoAttack;

    public MacroEngine()
    {
        _autoAttack = new AutoAttackPolicy(_cooldowns);
    }

    public MacroState CurrentState => _stateMachine.Current;

    public ActionIntent Plan(MacroSnapshot snapshot, ClientProfile profile, IEnumerable<ActionIntent> moduleIntents, bool hasCastLock)
    {
        if (!_safetyGuard.CanRun(snapshot, out var reason))
        {
            return new ActionIntent
            {
                Type = ActionIntentType.Pause,
                Priority = 10_000,
                ActionId = "SAFETY_PAUSE",
                Reason = reason
            };
        }

        _stateMachine.Evaluate(snapshot);
        var intents = moduleIntents.Append(_autoAttack.Evaluate(profile.AutoAttack, snapshot.Target, snapshot.Timestamp));
        return _resolver.Resolve(intents, snapshot.Timestamp, hasCastLock);
    }

    public void MarkExecuted(ActionIntent intent, DateTimeOffset now)
    {
        if (intent.Type == ActionIntentType.None)
        {
            return;
        }

        _cooldowns.Start(intent.ActionId, TimeSpan.FromMilliseconds(Math.Max(50, intent.CooldownMs)), now);
        _resolver.MarkExecuted(intent, now);
        _autoAttack.MarkExecuted(intent, now);
    }
}
