using MacroApp.Licensing.Client.LicenseGate;
using MacroApp.Licensing.Client.SessionManager;

namespace MacroApp.Desktop.Services;

public sealed class LicenseBootstrapper
{
    private readonly ILicenseSessionManager _sessions;
    private readonly ILicenseGate _gate;

    public LicenseBootstrapper(ILicenseSessionManager sessions, ILicenseGate gate)
    {
        _sessions = sessions;
        _gate = gate;
    }

    public async Task<LicenseStartupState> GetStartupStateAsync(CancellationToken cancellationToken)
    {
        var session = await _sessions.LoadEncryptedSessionAsync(cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            return LicenseStartupState.RequiresLoginOrActivation;
        }

        var canStart = await _gate.EnsureCanRunAsync("Macro.Start", cancellationToken).ConfigureAwait(false);
        return canStart.Allowed ? LicenseStartupState.Licensed : LicenseStartupState.RequiresLoginOrActivation;
    }
}

public enum LicenseStartupState
{
    RequiresLoginOrActivation,
    Licensed
}
