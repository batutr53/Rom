using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

public sealed class ClickSlotViewModel : ObservableObject
{
    public ClickSlotViewModel(ClickSlotSettings model)
    {
        Model = model;
    }

    public ClickSlotSettings Model { get; }

    public string Name
    {
        get => Model.Name;
        set { if (Model.Name != value) { Model.Name = value; OnPropertyChanged(); } }
    }

    public bool IsEnabled
    {
        get => Model.IsEnabled;
        set { if (Model.IsEnabled != value) { Model.IsEnabled = value; OnPropertyChanged(); } }
    }

    public int X
    {
        get => Model.Point.X;
        set { if (Model.Point.X != value) { Model.Point = new ClientPoint(Math.Max(0, value), Model.Point.Y); OnPropertyChanged(); } }
    }

    public int Y
    {
        get => Model.Point.Y;
        set { if (Model.Point.Y != value) { Model.Point = new ClientPoint(Model.Point.X, Math.Max(0, value)); OnPropertyChanged(); } }
    }

    public int PeriodMs
    {
        get => Model.PeriodMs;
        set { if (Model.PeriodMs != value) { Model.PeriodMs = Math.Max(50, value); OnPropertyChanged(); } }
    }

    public void SetPoint(ClientPoint point)
    {
        Model.Point = point;
        OnPropertyChanged(nameof(X));
        OnPropertyChanged(nameof(Y));
    }
}
