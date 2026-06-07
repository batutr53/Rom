using MacroApp.Licensing.Client.LicenseGate;
using MacroApp.Licensing.Client.SessionManager;
using MacroLicense.Contracts.SharedEnums;

namespace MacroApp.Licensing.Client.Tests;

public sealed class LicenseGateTests
{
    [Fact]
    public async Task Gate_denies_when_no_session_exists()
    {
        var gate = new LicenseGate.LicenseGate(new FakeSessionManager(null));

        var result = await gate.EnsureCanRunAsync("AutoAttack", CancellationToken.None);

        Assert.False(result.Allowed);
    }

    [Fact]
    public async Task Gate_allows_enabled_feature_inside_session_window()
    {
        var session = new ClientLicenseSession(
            Guid.NewGuid(),
            Guid.NewGuid(),
            LicensePlan.Paid30Days,
            DateTimeOffset.UtcNow.AddDays(30),
            "token",
            DateTimeOffset.UtcNow.AddMinutes(5),
            DateTimeOffset.UtcNow.AddMinutes(30),
            null,
            true,
            DateTimeOffset.UtcNow.AddDays(30),
            new[] { "AutoAttack" },
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);
        var gate = new LicenseGate.LicenseGate(new FakeSessionManager(session));

        var result = await gate.EnsureCanRunAsync("AutoAttack", CancellationToken.None);

        Assert.True(result.Allowed);
        Assert.True(gate.HasValidSession());
    }
}

internal sealed class FakeSessionManager : ILicenseSessionManager
{
    private readonly ClientLicenseSession? _session;
    private EventHandler<LicenseInvalidatedEventArgs>? _licenseInvalidated;

    public FakeSessionManager(ClientLicenseSession? session)
    {
        _session = session;
    }

    public event EventHandler<LicenseInvalidatedEventArgs>? LicenseInvalidated
    {
        add => _licenseInvalidated += value;
        remove => _licenseInvalidated -= value;
    }

    public Task<ClientLicenseSession?> LoadEncryptedSessionAsync(CancellationToken cancellationToken) => Task.FromResult(_session);
    public Task SaveEncryptedSessionAsync(ClientLicenseSession session, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task ClearSessionAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<ClientLicenseSession?> RefreshIfNeededAsync(CancellationToken cancellationToken) => Task.FromResult(_session);
    public Task StartHeartbeatLoopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StopHeartbeatLoopAsync() => Task.CompletedTask;
}
