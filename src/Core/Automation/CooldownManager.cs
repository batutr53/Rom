using BabeMacro.Core.Services;

namespace BabeMacro.Core.Automation;

public sealed class CooldownManager : ICooldownManager
{
    private readonly Dictionary<string, DateTimeOffset> _readyAt = new(StringComparer.OrdinalIgnoreCase);

    public bool Ready(string actionId, DateTimeOffset now)
    {
        return !_readyAt.TryGetValue(actionId, out var readyAt) || now >= readyAt;
    }

    public void Start(string actionId, TimeSpan duration, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(actionId))
        {
            return;
        }

        _readyAt[actionId] = now.Add(duration);
    }

    public TimeSpan Remaining(string actionId, DateTimeOffset now)
    {
        return !_readyAt.TryGetValue(actionId, out var readyAt) || now >= readyAt
            ? TimeSpan.Zero
            : readyAt - now;
    }

    public IReadOnlyDictionary<string, TimeSpan> Snapshot(DateTimeOffset now)
    {
        return _readyAt.ToDictionary(pair => pair.Key, pair => Remaining(pair.Key, now), StringComparer.OrdinalIgnoreCase);
    }
}
