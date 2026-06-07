using MacroApp.Desktop.Services;

namespace MacroApp.Desktop.Workers;

public abstract class MacroWorkerBase
{
    private readonly IMacroWorkerLicenseGuard _licenseGuard;
    private readonly string _featureName;

    protected MacroWorkerBase(IMacroWorkerLicenseGuard licenseGuard, string featureName)
    {
        _licenseGuard = licenseGuard;
        _featureName = featureName;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await _licenseGuard.ThrowIfNotLicensedAsync(_featureName, cancellationToken).ConfigureAwait(false);
        while (!cancellationToken.IsCancellationRequested)
        {
            await _licenseGuard.ThrowIfNotLicensedAsync(_featureName, cancellationToken).ConfigureAwait(false);
            await ExecuteIterationAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    protected Task GateBeforeCommandAsync(CancellationToken cancellationToken)
    {
        return _licenseGuard.ThrowIfNotLicensedAsync(_featureName, cancellationToken);
    }

    protected abstract Task ExecuteIterationAsync(CancellationToken cancellationToken);
}
