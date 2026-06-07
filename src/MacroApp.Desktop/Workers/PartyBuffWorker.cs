using MacroApp.Desktop.Services;

namespace MacroApp.Desktop.Workers;

public sealed class PartyBuffWorker : MacroWorkerBase
{
    private readonly Func<CancellationToken, Task> _buffCycle;

    public PartyBuffWorker(IMacroWorkerLicenseGuard licenseGuard, Func<CancellationToken, Task> buffCycle)
        : base(licenseGuard, "PartyBuff")
    {
        _buffCycle = buffCycle;
    }

    protected override async Task ExecuteIterationAsync(CancellationToken cancellationToken)
    {
        await GateBeforeCommandAsync(cancellationToken).ConfigureAwait(false);
        await _buffCycle(cancellationToken).ConfigureAwait(false);
        await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
    }
}
