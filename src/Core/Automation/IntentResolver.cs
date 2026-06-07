using BabeMacro.Core.Models;

namespace BabeMacro.Core.Automation;

public sealed class IntentResolver
{
    private readonly Dictionary<ActionIntentType, DateTimeOffset> _lastActionAt = new();

    public ActionIntent Resolve(IEnumerable<ActionIntent> intents, DateTimeOffset now, bool hasCastLock)
    {
        return intents
            .Where(intent => intent.Type != ActionIntentType.None)
            .Where(intent => !hasCastLock || intent.InterruptsCast)
            .Where(intent => !IsSpam(intent, now))
            .OrderByDescending(intent => intent.Priority)
            .ThenBy(intent => intent.Type)
            .FirstOrDefault() ?? ActionIntent.None;
    }

    public void MarkExecuted(ActionIntent intent, DateTimeOffset now)
    {
        if (intent.Type != ActionIntentType.None)
        {
            _lastActionAt[intent.Type] = now;
        }
    }

    private bool IsSpam(ActionIntent intent, DateTimeOffset now)
    {
        if (!_lastActionAt.TryGetValue(intent.Type, out var lastActionAt))
        {
            return false;
        }

        var spamGuardMs = Math.Max(80, Math.Min(250, intent.CooldownMs / 4));
        return now - lastActionAt < TimeSpan.FromMilliseconds(spamGuardMs);
    }
}
