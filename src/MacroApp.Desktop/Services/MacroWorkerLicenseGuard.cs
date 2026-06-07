using MacroApp.Licensing.Client.LicenseGate;

namespace MacroApp.Desktop.Services;

public sealed class MacroWorkerLicenseGuard : IMacroWorkerLicenseGuard
{
    private readonly ILicenseGate _licenseGate;

    public MacroWorkerLicenseGuard(ILicenseGate licenseGate)
    {
        _licenseGate = licenseGate;
    }

    public async Task ThrowIfNotLicensedAsync(string featureName, CancellationToken cancellationToken)
    {
        var result = await _licenseGate.EnsureCanRunAsync(featureName, cancellationToken).ConfigureAwait(false);
        if (!result.Allowed)
        {
            throw new LicenseGateDeniedException(featureName, result.Reason);
        }
    }

    public async Task<bool> CanExecuteFeatureAsync(string featureName, CancellationToken cancellationToken)
    {
        var result = await _licenseGate.EnsureCanRunAsync(featureName, cancellationToken).ConfigureAwait(false);
        return result.Allowed;
    }
}

public sealed class LicenseGateDeniedException : Exception
{
    public LicenseGateDeniedException(string featureName, string reason)
        : base($"Feature '{featureName}' is not licensed: {reason}")
    {
        FeatureName = featureName;
        Reason = reason;
    }

    public string FeatureName { get; }
    public string Reason { get; }
}
