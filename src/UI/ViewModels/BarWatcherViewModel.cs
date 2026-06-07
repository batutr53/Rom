using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

public sealed class BarWatcherViewModel : ObservableObject
{
    public BarWatcherViewModel(BarWatcherSettings model)
    {
        Model = model;
    }

    public BarWatcherSettings Model { get; }
    public string Name => Model.Name;

    public bool IsEnabled
    {
        get => Model.IsEnabled;
        set { if (Model.IsEnabled != value) { Model.IsEnabled = value; OnPropertyChanged(); } }
    }

    public int X
    {
        get => Model.Area.X;
        set => SetArea(new ClientRect(Math.Max(0, value), Model.Area.Y, Model.Area.Width, Model.Area.Height), nameof(X));
    }

    public int Y
    {
        get => Model.Area.Y;
        set => SetArea(new ClientRect(Model.Area.X, Math.Max(0, value), Model.Area.Width, Model.Area.Height), nameof(Y));
    }

    public int Width
    {
        get => Model.Area.Width;
        set => SetArea(new ClientRect(Model.Area.X, Model.Area.Y, Math.Max(1, value), Model.Area.Height), nameof(Width));
    }

    public int Height
    {
        get => Model.Area.Height;
        set => SetArea(new ClientRect(Model.Area.X, Model.Area.Y, Model.Area.Width, Math.Max(1, value)), nameof(Height));
    }

    public int ThresholdPercent
    {
        get => Model.ThresholdPercent;
        set { if (Model.ThresholdPercent != value) { Model.ThresholdPercent = Math.Clamp(value, 1, 99); OnPropertyChanged(); } }
    }

    public int HysteresisPercent
    {
        get => Model.HysteresisPercent;
        set { if (Model.HysteresisPercent != value) { Model.HysteresisPercent = Math.Clamp(value, 0, 50); OnPropertyChanged(); } }
    }

    public double Tolerance
    {
        get => Model.Tolerance;
        set { if (Math.Abs(Model.Tolerance - value) > 0.001) { Model.Tolerance = Math.Max(0, value); OnPropertyChanged(); } }
    }

    public int CooldownMs
    {
        get => Model.CooldownMs;
        set { if (Model.CooldownMs != value) { Model.CooldownMs = Math.Max(0, value); OnPropertyChanged(); } }
    }

    public string Key
    {
        get => Model.Key;
        set { if (Model.Key != value) { Model.Key = value; OnPropertyChanged(); } }
    }

    public BarTriggerMode TriggerMode
    {
        get => Model.TriggerMode;
        set { if (Model.TriggerMode != value) { Model.TriggerMode = value; OnPropertyChanged(); } }
    }

    public IEnumerable<BarTriggerMode> TriggerModes { get; } = Enum.GetValues<BarTriggerMode>();

    public void OnPropertyChangedFromOwner()
    {
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(X));
        OnPropertyChanged(nameof(Y));
        OnPropertyChanged(nameof(Width));
        OnPropertyChanged(nameof(Height));
        OnPropertyChanged(nameof(ThresholdPercent));
        OnPropertyChanged(nameof(HysteresisPercent));
        OnPropertyChanged(nameof(Tolerance));
        OnPropertyChanged(nameof(CooldownMs));
        OnPropertyChanged(nameof(Key));
        OnPropertyChanged(nameof(TriggerMode));
    }

    public void SetArea(ClientRect area)
    {
        Model.Area = area;
        OnPropertyChanged(nameof(X));
        OnPropertyChanged(nameof(Y));
        OnPropertyChanged(nameof(Width));
        OnPropertyChanged(nameof(Height));
    }

    private void SetArea(ClientRect area, string propertyName)
    {
        Model.Area = area;
        OnPropertyChanged(propertyName);
    }
}
