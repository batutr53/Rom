using System.Collections.Concurrent;
using MacroLicense.Application.Security;

namespace MacroLicense.Infrastructure.Redis;

public sealed class InMemoryNonceStore : INonceStore
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _reserved = new();

    public Task<bool> TryReserveAsync(string purpose, string nonce, TimeSpan ttl, CancellationToken cancellationToken)
    {
        Cleanup();
        var key = $"{purpose}:{nonce}";
        var expires = DateTimeOffset.UtcNow.Add(ttl);
        return Task.FromResult(_reserved.TryAdd(key, expires));
    }

    public Task MarkUsedAsync(string purpose, string nonce, TimeSpan ttl, CancellationToken cancellationToken)
    {
        _reserved[$"{purpose}:{nonce}"] = DateTimeOffset.UtcNow.Add(ttl);
        return Task.CompletedTask;
    }

    private void Cleanup()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var item in _reserved.Where(x => x.Value <= now))
        {
            _reserved.TryRemove(item.Key, out _);
        }
    }
}
