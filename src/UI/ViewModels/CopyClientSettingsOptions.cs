namespace BabeMacro.UI.ViewModels;

public sealed class CopyClientSettingsOptions : ObservableObject
{
    private bool _copyPerformance = true;
    private bool _copyBars = true;
    private bool _copyAutoAttack = true;
    private bool _copyMacros = true;
    private bool _copyClicks = true;
    private bool _copyParty = true;
    private bool _copyGuard = true;
    private bool _copyAlerts = true;

    public bool CopyPerformance
    {
        get => _copyPerformance;
        set => SetProperty(ref _copyPerformance, value);
    }

    public bool CopyBars
    {
        get => _copyBars;
        set => SetProperty(ref _copyBars, value);
    }

    public bool CopyAutoAttack
    {
        get => _copyAutoAttack;
        set => SetProperty(ref _copyAutoAttack, value);
    }

    public bool CopyMacros
    {
        get => _copyMacros;
        set => SetProperty(ref _copyMacros, value);
    }

    public bool CopyClicks
    {
        get => _copyClicks;
        set => SetProperty(ref _copyClicks, value);
    }

    public bool CopyParty
    {
        get => _copyParty;
        set => SetProperty(ref _copyParty, value);
    }

    public bool CopyGuard
    {
        get => _copyGuard;
        set => SetProperty(ref _copyGuard, value);
    }

    public bool CopyAlerts
    {
        get => _copyAlerts;
        set => SetProperty(ref _copyAlerts, value);
    }

    public static CopyClientSettingsOptions All() => new();
}
