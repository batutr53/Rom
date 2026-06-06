using Rom.Core.Models;

namespace Rom.UI.ViewModels;

public sealed class AttackSkillViewModel : ObservableObject
{
    public AttackSkillViewModel(AttackSkillSettings model)
    {
        Model = model;
    }

    public AttackSkillSettings Model { get; }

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

    public string Key
    {
        get => Model.Key;
        set { if (Model.Key != value) { Model.Key = value; OnPropertyChanged(); } }
    }

    public int CooldownMs
    {
        get => Model.CooldownMs;
        set { if (Model.CooldownMs != value) { Model.CooldownMs = Math.Max(50, value); OnPropertyChanged(); } }
    }

    public int CastMs
    {
        get => Model.CastMs;
        set { if (Model.CastMs != value) { Model.CastMs = Math.Max(0, value); OnPropertyChanged(); } }
    }

    public int Priority
    {
        get => Model.Priority;
        set { if (Model.Priority != value) { Model.Priority = value; OnPropertyChanged(); } }
    }

    public bool RequiresTarget
    {
        get => Model.RequiresTarget;
        set { if (Model.RequiresTarget != value) { Model.RequiresTarget = value; OnPropertyChanged(); } }
    }
}
