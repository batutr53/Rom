using MacroApp.Desktop.Services;

namespace MacroApp.Desktop.Workers;

public sealed class AutoHpMpWorker : MacroWorkerBase
{
    private readonly Func<CancellationToken, Task<bool>> _shouldUsePotion;
    private readonly Func<CancellationToken, Task> _usePotion;

    public AutoHpMpWorker(IMacroWorkerLicenseGuard licenseGuard, Func<CancellationToken, Task<bool>> shouldUsePotion, Func<CancellationToken, Task> usePotion)
        : base(licenseGuard, "AutoHpMp")
    {
        _shouldUsePotion = shouldUsePotion;
        _usePotion = usePotion;
    }

    protected override async Task ExecuteIterationAsync(CancellationToken cancellationToken)
    {
        await GateBeforeCommandAsync(cancellationToken).ConfigureAwait(false);
        if (await _shouldUsePotion(cancellationToken).ConfigureAwait(false))
        {
            await GateBeforeCommandAsync(cancellationToken).ConfigureAwait(false);
            await _usePotion(cancellationToken).ConfigureAwait(false);
        }

        await Task.Delay(100, cancellationToken).ConfigureAwait(false);
    }
}
