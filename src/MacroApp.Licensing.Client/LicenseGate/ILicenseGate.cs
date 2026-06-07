using MacroLicense.Contracts.SharedEnums;

namespace MacroApp.Licensing.Client.LicenseGate;

public interface ILicenseGate
{
    event EventHandler<LicenseGateInvalidatedEventArgs>? LicenseInvalidated;
    Task<LicenseGateResult> EnsureCanRunAsync(string featureName, CancellationToken cancellationToken);
    bool HasValidSession();
}

public sealed record LicenseGateResult(
    bool Allowed,
    string Reason,
    LicensePlan Plan,
    DateTimeOffset ExpiresAtUtc,
    int? MaxClients,
    bool UnlimitedClients,
    DateTimeOffset? UnlimitedClientsUntilUtc,
    IReadOnlyList<string> Features);

public sealed class LicenseGateInvalidatedEventArgs : EventArgs
{
    public LicenseGateInvalidatedEventArgs(string reason)
    {
        Reason = reason;
    }

    public string Reason { get; }
}
