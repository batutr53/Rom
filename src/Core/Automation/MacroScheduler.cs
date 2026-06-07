namespace BabeMacro.Core.Automation;

public sealed class MacroScheduler
{
    private readonly Dictionary<string, DateTimeOffset> _dueAt = new(StringComparer.OrdinalIgnoreCase);

    public bool IsDue(string id, DateTimeOffset now)
    {
        return !_dueAt.TryGetValue(id, out var dueAt) || now >= dueAt;
    }

    public DateTimeOffset ScheduleNext(string id, DateTimeOffset now, TimeSpan interval)
    {
        var safeInterval = interval < TimeSpan.FromMilliseconds(50) ? TimeSpan.FromMilliseconds(50) : interval;
        if (!_dueAt.TryGetValue(id, out var dueAt))
        {
            _dueAt[id] = now.Add(safeInterval);
            return _dueAt[id];
        }

        var next = dueAt.Add(safeInterval);
        while (next <= now)
        {
            next = next.Add(safeInterval);
        }

        _dueAt[id] = next;
        return next;
    }

    public void Reset(string id)
    {
        _dueAt.Remove(id);
    }
}
