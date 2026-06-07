using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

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

    public int RandomJitterMs
    {
        get => Model.RandomJitterMs;
        set { if (Model.RandomJitterMs != value) { Model.RandomJitterMs = Math.Max(0, value); OnPropertyChanged(); } }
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

    public string RemainingText
    {
        get
        {
            if (Model.NextDueAt is not { } dueAt)
            {
                return "-";
            }

            var remaining = dueAt - DateTimeOffset.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                return "Hazir";
            }

            return remaining.TotalSeconds >= 10
                ? $"{remaining.TotalSeconds:F0}s"
                : $"{remaining.TotalSeconds:F1}s";
        }
    }

    public void RefreshRuntime()
    {
        OnPropertyChanged(nameof(RemainingText));
    }
}
