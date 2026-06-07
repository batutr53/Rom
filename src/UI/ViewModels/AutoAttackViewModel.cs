using System.Collections.ObjectModel;
using System.Windows.Threading;
using System.Windows.Input;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

public sealed class AutoAttackViewModel : ObservableObject
{
    private readonly DispatcherTimer _runtimeTimer;

    public AutoAttackViewModel(AutoAttackSettings model)
    {
        Model = model;
        Skills = new ObservableCollection<AttackSkillViewModel>(model.Skills.Select(skill => new AttackSkillViewModel(skill)));
        TargetMobs = new ObservableCollection<TargetMobViewModel>(model.TargetMobs.Select(mob => new TargetMobViewModel(mob)));
        AddSkillCommand = new RelayCommand(AddSkill);
        AddTargetMobCommand = new RelayCommand(AddTargetMob);
        _runtimeTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _runtimeTimer.Tick += (_, _) => RefreshRuntime();
        _runtimeTimer.Start();
    }

    public AutoAttackSettings Model { get; }
    public ObservableCollection<AttackSkillViewModel> Skills { get; }
    public ObservableCollection<TargetMobViewModel> TargetMobs { get; }
    public ICommand AddSkillCommand { get; }
    public ICommand AddTargetMobCommand { get; }
    public bool IsEnabled
    {
        get => Model.IsEnabled;
        set { if (Model.IsEnabled != value) { Model.IsEnabled = value; OnPropertyChanged(); } }
    }

    public string TargetAcquireKey
    {
        get => Model.TargetAcquireKey;
        set { if (Model.TargetAcquireKey != value) { Model.TargetAcquireKey = value; OnPropertyChanged(); } }
    }

    public AutoAttackExecutionMode ExecutionMode
    {
        get => Model.ExecutionMode;
        set
        {
            if (Model.ExecutionMode != value)
            {
                Model.ExecutionMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsSequentialMode));
                OnPropertyChanged(nameof(IsComboMode));
            }
        }
    }

    public bool IsSequentialMode
    {
        get => Model.ExecutionMode == AutoAttackExecutionMode.Sirali;
        set
        {
            if (value)
            {
                ExecutionMode = AutoAttackExecutionMode.Sirali;
            }
        }
    }

    public bool IsComboMode
    {
        get => Model.ExecutionMode == AutoAttackExecutionMode.Combo;
        set
        {
            if (value)
            {
                ExecutionMode = AutoAttackExecutionMode.Combo;
            }
        }
    }

    public bool IsTargetAcquireEnabled
    {
        get => Model.IsTargetAcquireEnabled;
        set { if (Model.IsTargetAcquireEnabled != value) { Model.IsTargetAcquireEnabled = value; OnPropertyChanged(); } }
    }

    public bool IsOcrEnabled
    {
        get => Model.IsOcrEnabled;
        set { if (Model.IsOcrEnabled != value) { Model.IsOcrEnabled = value; OnPropertyChanged(); } }
    }

    public int OcrIntervalMs
    {
        get => Model.OcrIntervalMs;
        set { if (Model.OcrIntervalMs != value) { Model.OcrIntervalMs = Math.Max(100, value); OnPropertyChanged(); } }
    }

    public int TargetNameX
    {
        get => Model.TargetNameArea.X;
        set => SetArea(Model.TargetNameArea with { X = value });
    }

    public int TargetNameY
    {
        get => Model.TargetNameArea.Y;
        set => SetArea(Model.TargetNameArea with { Y = value });
    }

    public int TargetNameWidth
    {
        get => Model.TargetNameArea.Width;
        set => SetArea(Model.TargetNameArea with { Width = Math.Max(1, value) });
    }

    public int TargetNameHeight
    {
        get => Model.TargetNameArea.Height;
        set => SetArea(Model.TargetNameArea with { Height = Math.Max(1, value) });
    }

    public string BasicAttackKey
    {
        get => Model.BasicAttackKey;
        set { if (Model.BasicAttackKey != value) { Model.BasicAttackKey = value; OnPropertyChanged(); } }
    }

    public int TargetRefreshIntervalMs
    {
        get => Model.TargetRefreshIntervalMs;
        set { if (Model.TargetRefreshIntervalMs != value) { Model.TargetRefreshIntervalMs = Math.Max(100, value); OnPropertyChanged(); } }
    }

    public int AttackTickMs
    {
        get => Model.AttackTickMs;
        set { if (Model.AttackTickMs != value) { Model.AttackTickMs = Math.Max(50, value); OnPropertyChanged(); } }
    }

    public int BasicAttackRandomJitterMs
    {
        get => Model.BasicAttackRandomJitterMs;
        set { if (Model.BasicAttackRandomJitterMs != value) { Model.BasicAttackRandomJitterMs = Math.Max(0, value); OnPropertyChanged(); } }
    }

    public string BasicAttackRemainingText
    {
        get
        {
            if (Model.BasicAttackNextDueAt is not { } dueAt)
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

    public void RefreshFromModel()
    {
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(TargetAcquireKey));
        OnPropertyChanged(nameof(ExecutionMode));
        OnPropertyChanged(nameof(IsSequentialMode));
        OnPropertyChanged(nameof(IsComboMode));
        OnPropertyChanged(nameof(IsTargetAcquireEnabled));
        OnPropertyChanged(nameof(IsOcrEnabled));
        OnPropertyChanged(nameof(OcrIntervalMs));
        OnPropertyChanged(nameof(BasicAttackKey));
        OnPropertyChanged(nameof(TargetRefreshIntervalMs));
        OnPropertyChanged(nameof(AttackTickMs));
        OnPropertyChanged(nameof(BasicAttackRandomJitterMs));
        OnPropertyChanged(nameof(BasicAttackRemainingText));

        Skills.Clear();
        foreach (var skill in Model.Skills)
        {
            Skills.Add(new AttackSkillViewModel(skill));
        }

        TargetMobs.Clear();
        foreach (var mob in Model.TargetMobs)
        {
            TargetMobs.Add(new TargetMobViewModel(mob));
        }
    }

    private void AddSkill()
    {
        var order = Model.Skills.Count + 1;
        var skill = new AttackSkillSettings
        {
            Name = $"Skill {order}",
            Key = order <= 9 ? order.ToString() : "1",
            CooldownMs = 1000,
            CastMs = 0,
            Priority = 100 - order
        };
        Model.Skills.Add(skill);
        Skills.Add(new AttackSkillViewModel(skill));
    }

    private void AddTargetMob()
    {
        var mob = new TargetMobSettings { Name = "Mob" };
        Model.TargetMobs.Add(mob);
        TargetMobs.Add(new TargetMobViewModel(mob));
    }

    public void SetTargetNameArea(ClientRect area)
    {
        SetArea(area);
    }

    private void SetArea(ClientRect area)
    {
        Model.TargetNameArea = area;
        OnPropertyChanged(nameof(TargetNameX));
        OnPropertyChanged(nameof(TargetNameY));
        OnPropertyChanged(nameof(TargetNameWidth));
        OnPropertyChanged(nameof(TargetNameHeight));
    }

    private void RefreshRuntime()
    {
        foreach (var skill in Skills)
        {
            skill.RefreshRuntime();
        }

        OnPropertyChanged(nameof(BasicAttackRemainingText));
    }
}
