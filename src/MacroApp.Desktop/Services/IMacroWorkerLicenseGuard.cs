namespace MacroApp.Desktop.Services;

public interface IMacroWorkerLicenseGuard
{
    Task ThrowIfNotLicensedAsync(string featureName, CancellationToken cancellationToken);
    Task<bool> CanExecuteFeatureAsync(string featureName, CancellationToken cancellationToken);
}
