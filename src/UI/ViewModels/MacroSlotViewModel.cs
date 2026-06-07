using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

public sealed class MacroSlotViewModel : ObservableObject
{
    public MacroSlotViewModel(MacroSlotSettings model)
    {
        Model = model;
    }

    public MacroSlotSettings Model { get; }

    public bool IsEnabled
    {
        get => Model.IsEnabled;
        set { if (Model.IsEnabled != value) { Model.IsEnabled = value; OnPropertyChanged(); } }
    }

    public int Order
    {
        get => Model.Order;
        set { if (Model.Order != value) { Model.Order = value; OnPropertyChanged(); } }
    }

    public string Key
    {
        get => Model.Key;
        set { if (Model.Key != value) { Model.Key = value; OnPropertyChanged(); } }
    }

    public double IntervalSeconds
    {
        get => Model.IntervalSeconds;
        set { if (Math.Abs(Model.IntervalSeconds - value) > 0.001) { Model.IntervalSeconds = Math.Max(0.05, value); OnPropertyChanged(); } }
    }
}
