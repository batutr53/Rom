using BabeMacro.Core.Models;

namespace BabeMacro.Core.Automation;

public sealed class SelfSustainPolicy
{
    private readonly CooldownManager _cooldowns;
    private readonly Dictionary<string, bool> _armed = new(StringComparer.OrdinalIgnoreCase);

    public SelfSustainPolicy(CooldownManager cooldowns)
    {
        _cooldowns = cooldowns;
    }

    public ActionIntent Evaluate(BarWatcherSettings settings, int percent, bool shouldTrigger, bool isRecovered, DateTimeOffset now)
    {
        if (!settings.IsEnabled)
        {
            return ActionIntent.None;
        }

        var actionId = settings.Name.Equals("MP", StringComparison.OrdinalIgnoreCase) ? "SELF_MP" : "SELF_HP";
        var isHp = actionId == "SELF_HP";
        var threshold = Math.Clamp(settings.ThresholdPercent, 1, 99);
        var exitThreshold = Math.Clamp(threshold + Math.Max(1, settings.HysteresisPercent), 1, 100);

        if (isRecovered || percent >= exitThreshold)
        {
            _armed[actionId] = true;
        }

        if (!_armed.TryGetValue(actionId, out var armed))
        {
            armed = true;
        }

        if (!armed || (!shouldTrigger && percent > threshold) || !_cooldowns.Ready(actionId, now))
        {
            return ActionIntent.None;
        }

        return new ActionIntent
        {
            Type = isHp ? ActionIntentType.UseSelfHpPotion : ActionIntentType.UseSelfMpPotion,
            Priority = isHp ? 1000 : 900,
            ActionId = actionId,
            Key = settings.Key,
            CooldownMs = settings.CooldownMs,
            Reason = $"{settings.Name} {percent}% <= {threshold}%",
            InterruptsCast = isHp
        };
    }

    public void MarkExecuted(ActionIntent intent, DateTimeOffset now)
    {
        if (intent.Type is not (ActionIntentType.UseSelfHpPotion or ActionIntentType.UseSelfMpPotion))
        {
            return;
        }

        _armed[intent.ActionId] = false;
        _cooldowns.Start(intent.ActionId, TimeSpan.FromMilliseconds(Math.Max(50, intent.CooldownMs)), now);
    }
}
