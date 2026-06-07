using MacroApp.Licensing.Client.LicenseGate;

namespace MacroApp.Desktop.Services;

public sealed class WorkerCancellationCoordinator : IDisposable
{
    private readonly ILicenseGate _licenseGate;
    private readonly object _gate = new();
    private CancellationTokenSource _workers = new();

    public WorkerCancellationCoordinator(ILicenseGate licenseGate)
    {
        _licenseGate = licenseGate;
        _licenseGate.LicenseInvalidated += OnLicenseInvalidated;
    }

    public CancellationToken Token
    {
        get
        {
            lock (_gate)
            {
                return _workers.Token;
            }
        }
    }

    public CancellationToken ResetForNewRun()
    {
        lock (_gate)
        {
            _workers.Dispose();
            _workers = new CancellationTokenSource();
            return _workers.Token;
        }
    }

    public void StopAll()
    {
        lock (_gate)
        {
            if (!_workers.IsCancellationRequested)
            {
                _workers.Cancel();
            }
        }
    }

    public void Dispose()
    {
        _licenseGate.LicenseInvalidated -= OnLicenseInvalidated;
        _workers.Dispose();
    }

    private void OnLicenseInvalidated(object? sender, LicenseGateInvalidatedEventArgs e)
    {
        StopAll();
    }
}
