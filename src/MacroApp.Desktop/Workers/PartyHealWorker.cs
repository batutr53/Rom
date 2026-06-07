using MacroApp.Desktop.Services;

namespace MacroApp.Desktop.Workers;

public sealed class PartyHealWorker : MacroWorkerBase
{
    private readonly Func<CancellationToken, Task> _healCycle;

    public PartyHealWorker(IMacroWorkerLicenseGuard licenseGuard, Func<CancellationToken, Task> healCycle)
        : base(licenseGuard, "PartyHeal")
    {
        _healCycle = healCycle;
    }

    protected override async Task ExecuteIterationAsync(CancellationToken cancellationToken)
    {
        await GateBeforeCommandAsync(cancellationToken).ConfigureAwait(false);
        await _healCycle(cancellationToken).ConfigureAwait(false);
        await Task.Delay(100, cancellationToken).ConfigureAwait(false);
    }
}
