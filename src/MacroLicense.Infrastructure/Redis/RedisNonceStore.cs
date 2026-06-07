using MacroLicense.Application.Security;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace MacroLicense.Infrastructure.Redis;

public sealed class RedisNonceStore : INonceStore
{
    private readonly Lazy<ConnectionMultiplexer> _connection;

    public RedisNonceStore(IOptions<RedisOptions> options)
    {
        _connection = new Lazy<ConnectionMultiplexer>(() => ConnectionMultiplexer.Connect(options.Value.ConnectionString));
    }

    public async Task<bool> TryReserveAsync(string purpose, string nonce, TimeSpan ttl, CancellationToken cancellationToken)
    {
        var key = FormatKey(purpose, nonce);
        return await _connection.Value.GetDatabase().StringSetAsync(key, "reserved", ttl, When.NotExists).ConfigureAwait(false);
    }

    public Task MarkUsedAsync(string purpose, string nonce, TimeSpan ttl, CancellationToken cancellationToken)
    {
        var key = FormatKey(purpose, nonce);
        return _connection.Value.GetDatabase().StringSetAsync(key, "used", ttl);
    }

    private static RedisKey FormatKey(string purpose, string nonce) => $"license:nonce:{purpose}:{nonce}";
}
