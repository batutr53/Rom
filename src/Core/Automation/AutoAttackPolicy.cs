using BabeMacro.Core.Models;

namespace BabeMacro.Core.Automation;

public sealed class AutoAttackPolicy
{
    private readonly CooldownManager _cooldowns;

    public AutoAttackPolicy(CooldownManager cooldowns)
    {
        _cooldowns = cooldowns;
    }

    public ActionIntent Evaluate(AutoAttackSettings settings, TargetStatus target, DateTimeOffset now)
    {
        if (!settings.IsEnabled)
        {
            return ActionIntent.None;
        }

        if ((!target.Exists || !target.IsValid) && settings.IsTargetAcquireEnabled)
        {
            return _cooldowns.Ready("TARGET_ACQUIRE", now)
                ? new ActionIntent
                {
                    Type = ActionIntentType.AcquireTarget,
                    Priority = 300,
                    ActionId = "TARGET_ACQUIRE",
                    Key = settings.TargetAcquireKey,
                    CooldownMs = settings.TargetRefreshIntervalMs,
                    Reason = "Hedef yok"
                }
                : ActionIntent.None;
        }

        if (target.IsTooFar)
        {
            return new ActionIntent
            {
                Type = ActionIntentType.Reposition,
                Priority = 250,
                ActionId = "REPOSITION",
                Reason = "Hedef uzak"
            };
        }

        var nextSkill = settings.Skills
            .Where(skill => skill.IsEnabled)
            .Where(skill => !skill.RequiresTarget || target.IsValid)
            .Where(skill => _cooldowns.Ready(skill.Name, now))
            .OrderByDescending(skill => skill.Priority)
            .FirstOrDefault();

        if (nextSkill is not null)
        {
            return new ActionIntent
            {
                Type = ActionIntentType.CastAttackSkill,
                Priority = nextSkill.Priority,
                ActionId = nextSkill.Name,
                Key = nextSkill.Key,
                CastMs = nextSkill.CastMs,
                CooldownMs = nextSkill.CooldownMs,
                Reason = $"{nextSkill.Name} hazir"
            };
        }

        return _cooldowns.Ready("BASIC_ATTACK", now)
            ? new ActionIntent
            {
                Type = ActionIntentType.BasicAttack,
                Priority = 100,
                ActionId = "BASIC_ATTACK",
                Key = settings.BasicAttackKey,
                CooldownMs = Math.Max(100, settings.AttackTickMs),
                Reason = "Temel atak"
            }
            : ActionIntent.None;
    }

    public void MarkExecuted(ActionIntent intent, DateTimeOffset now)
    {
        if (intent.Type is ActionIntentType.AcquireTarget or ActionIntentType.BasicAttack or ActionIntentType.CastAttackSkill)
        {
            _cooldowns.Start(intent.ActionId, TimeSpan.FromMilliseconds(Math.Max(50, intent.CooldownMs)), now);
        }
    }
}
