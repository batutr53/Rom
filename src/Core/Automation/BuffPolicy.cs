using BabeMacro.Core.Models;

namespace BabeMacro.Core.Automation;

public sealed class BuffPolicy
{
    private readonly Dictionary<string, DateTimeOffset> _expiresAt = new(StringComparer.OrdinalIgnoreCase);

    public ActionIntent Evaluate(string name, bool enabled, string key, int durationMs, int recastBeforeExpireMs, int castDelayMs, int priority, DateTimeOffset now)
    {
        if (!enabled)
        {
            return ActionIntent.None;
        }

        if (_expiresAt.TryGetValue(name, out var expiresAt) && expiresAt - now > TimeSpan.FromMilliseconds(recastBeforeExpireMs))
        {
            return ActionIntent.None;
        }

        return new ActionIntent
        {
            Type = ActionIntentType.CastBuff,
            Priority = priority,
            ActionId = $"BUFF_{name}",
            Key = key,
            CastMs = castDelayMs,
            CooldownMs = Math.Max(100, durationMs - recastBeforeExpireMs),
            Reason = $"{name} yenile"
        };
    }

    public void MarkExecuted(ActionIntent intent, int durationMs, DateTimeOffset now)
    {
        if (intent.Type == ActionIntentType.CastBuff)
        {
            _expiresAt[intent.ActionId] = now.AddMilliseconds(Math.Max(100, durationMs));
        }
    }
}
