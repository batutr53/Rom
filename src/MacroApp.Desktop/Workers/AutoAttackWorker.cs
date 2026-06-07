using MacroApp.Desktop.Services;

namespace MacroApp.Desktop.Workers;

public sealed class AutoAttackWorker : MacroWorkerBase
{
    private readonly Func<CancellationToken, Task> _sendAttackCommand;

    public AutoAttackWorker(IMacroWorkerLicenseGuard licenseGuard, Func<CancellationToken, Task> sendAttackCommand)
        : base(licenseGuard, "AutoAttack")
    {
        _sendAttackCommand = sendAttackCommand;
    }

    protected override async Task ExecuteIterationAsync(CancellationToken cancellationToken)
    {
        await GateBeforeCommandAsync(cancellationToken).ConfigureAwait(false);
        await _sendAttackCommand(cancellationToken).ConfigureAwait(false);
        await Task.Delay(250, cancellationToken).ConfigureAwait(false);
    }
}
