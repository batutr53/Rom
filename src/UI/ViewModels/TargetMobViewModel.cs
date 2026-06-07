using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

public sealed class TargetMobViewModel : ObservableObject
{
    public TargetMobViewModel(TargetMobSettings model)
    {
        Model = model;
    }

    public TargetMobSettings Model { get; }

    public bool IsEnabled
    {
        get => Model.IsEnabled;
        set { if (Model.IsEnabled != value) { Model.IsEnabled = value; OnPropertyChanged(); } }
    }

    public string Name
    {
        get => Model.Name;
        set { if (Model.Name != value) { Model.Name = value; OnPropertyChanged(); } }
    }
}
