using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

public sealed class ClientAlertViewModel : ObservableObject
{
    public ClientAlertViewModel(ClientAlertSettings model)
    {
        Model = model;
    }

    public ClientAlertSettings Model { get; }

    public bool BeepOnGuard
    {
        get => Model.BeepOnGuard;
        set { if (Model.BeepOnGuard != value) { Model.BeepOnGuard = value; OnPropertyChanged(); } }
    }

    public bool BeepOnCriticalHp
    {
        get => Model.BeepOnCriticalHp;
        set { if (Model.BeepOnCriticalHp != value) { Model.BeepOnCriticalHp = value; OnPropertyChanged(); } }
    }

    public int CriticalHpPercent
    {
        get => Model.CriticalHpPercent;
        set { if (Model.CriticalHpPercent != value) { Model.CriticalHpPercent = Math.Clamp(value, 1, 99); OnPropertyChanged(); } }
    }

    public int RepeatIntervalMs
    {
        get => Model.RepeatIntervalMs;
        set { if (Model.RepeatIntervalMs != value) { Model.RepeatIntervalMs = Math.Clamp(value, 1000, 60000); OnPropertyChanged(); } }
    }

    public void RefreshFromModel()
    {
        OnPropertyChanged(nameof(BeepOnGuard));
        OnPropertyChanged(nameof(BeepOnCriticalHp));
        OnPropertyChanged(nameof(CriticalHpPercent));
        OnPropertyChanged(nameof(RepeatIntervalMs));
    }
}
