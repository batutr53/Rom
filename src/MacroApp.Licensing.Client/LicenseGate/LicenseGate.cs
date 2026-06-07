using MacroApp.Licensing.Client.SessionManager;
using MacroLicense.Contracts.SharedEnums;

namespace MacroApp.Licensing.Client.LicenseGate;

public sealed class LicenseGate : ILicenseGate
{
    private readonly ILicenseSessionManager _sessions;
    private ClientLicenseSession? _lastKnownSession;

    public LicenseGate(ILicenseSessionManager sessions)
    {
        _sessions = sessions;
        _sessions.LicenseInvalidated += (_, args) => LicenseInvalidated?.Invoke(this, new LicenseGateInvalidatedEventArgs(args.Reason));
    }

    public event EventHandler<LicenseGateInvalidatedEventArgs>? LicenseInvalidated;

    public async Task<LicenseGateResult> EnsureCanRunAsync(string featureName, CancellationToken cancellationToken)
    {
        var session = await _sessions.RefreshIfNeededAsync(cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            return Denied("No active license session.");
        }

        _lastKnownSession = session;
        if (!session.IsOnlineSessionValid(DateTimeOffset.UtcNow) && !session.IsWithinOfflineGrace(DateTimeOffset.UtcNow))
        {
            LicenseInvalidated?.Invoke(this, new LicenseGateInvalidatedEventArgs("License session expired."));
            return Denied("License session expired.");
        }

        if (!session.Features.Contains(featureName, StringComparer.OrdinalIgnoreCase))
        {
            return Denied($"Feature '{featureName}' is not enabled for this license.");
        }

        return new LicenseGateResult(true, "OK", session.Plan, session.LicenseExpiresAtUtc, session.MaxClients, session.UnlimitedClients, session.UnlimitedClientsUntilUtc, session.Features);
    }

    public bool HasValidSession()
    {
        var now = DateTimeOffset.UtcNow;
        return _lastKnownSession is not null
            && (_lastKnownSession.IsOnlineSessionValid(now) || _lastKnownSession.IsWithinOfflineGrace(now));
    }

    private static LicenseGateResult Denied(string reason)
    {
        return new LicenseGateResult(false, reason, LicensePlan.Free3Days, DateTimeOffset.MinValue, 3, false, null, Array.Empty<string>());
    }
}
