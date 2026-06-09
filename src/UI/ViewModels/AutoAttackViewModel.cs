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
        ApplySelectedPresetCommand = new RelayCommand(ApplySelectedPreset);
        MoveSkillUpCommand = new RelayCommand(MoveSkillUp, p => p is AttackSkillViewModel skill && Skills.IndexOf(skill) > 0);
        MoveSkillDownCommand = new RelayCommand(MoveSkillDown, p => p is AttackSkillViewModel skill && Skills.IndexOf(skill) >= 0 && Skills.IndexOf(skill) < Skills.Count - 1);
        RemoveSkillCommand = new RelayCommand(RemoveSkill, p => p is AttackSkillViewModel);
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
    public ICommand ApplySelectedPresetCommand { get; }
    public ICommand MoveSkillUpCommand { get; }
    public ICommand MoveSkillDownCommand { get; }
    public ICommand RemoveSkillCommand { get; }
    public IEnumerable<AutoAttackPreset> Presets { get; } = Enum.GetValues<AutoAttackPreset>();

    public AutoAttackPreset SelectedPreset
    {
        get => Model.Preset;
        set { if (Model.Preset != value) { Model.Preset = value; OnPropertyChanged(); } }
    }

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

    public int TargetAcquireBurstCount
    {
        get => Model.TargetAcquireBurstCount;
        set { if (Model.TargetAcquireBurstCount != value) { Model.TargetAcquireBurstCount = Math.Clamp(value, 1, 5); OnPropertyChanged(); } }
    }

    public int TargetAcquireBurstDelayMs
    {
        get => Model.TargetAcquireBurstDelayMs;
        set { if (Model.TargetAcquireBurstDelayMs != value) { Model.TargetAcquireBurstDelayMs = Math.Clamp(value, 20, 500); OnPropertyChanged(); } }
    }

    public int AttackTickMs
    {
        get => Model.AttackTickMs;
        set { if (Model.AttackTickMs != value) { Model.AttackTickMs = Math.Max(50, value); OnPropertyChanged(); } }
    }

    public int BasicAttackBurstCount
    {
        get => Model.BasicAttackBurstCount;
        set { if (Model.BasicAttackBurstCount != value) { Model.BasicAttackBurstCount = Math.Clamp(value, 1, 8); OnPropertyChanged(); } }
    }

    public int BasicAttackBurstDelayMs
    {
        get => Model.BasicAttackBurstDelayMs;
        set { if (Model.BasicAttackBurstDelayMs != value) { Model.BasicAttackBurstDelayMs = Math.Clamp(value, 20, 500); OnPropertyChanged(); } }
    }

    public int BasicAttackRandomJitterMs
    {
        get => Model.BasicAttackRandomJitterMs;
        set { if (Model.BasicAttackRandomJitterMs != value) { Model.BasicAttackRandomJitterMs = Math.Max(0, value); OnPropertyChanged(); } }
    }

    public bool SendBasicAttackAfterSkill
    {
        get => Model.SendBasicAttackAfterSkill;
        set { if (Model.SendBasicAttackAfterSkill != value) { Model.SendBasicAttackAfterSkill = value; OnPropertyChanged(); } }
    }

    public int SkillGlobalDelayMs
    {
        get => Model.SkillGlobalDelayMs;
        set { if (Model.SkillGlobalDelayMs != value) { Model.SkillGlobalDelayMs = Math.Clamp(value, 0, 3000); OnPropertyChanged(); } }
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
        OnPropertyChanged(nameof(SelectedPreset));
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
        OnPropertyChanged(nameof(TargetAcquireBurstCount));
        OnPropertyChanged(nameof(TargetAcquireBurstDelayMs));
        OnPropertyChanged(nameof(AttackTickMs));
        OnPropertyChanged(nameof(BasicAttackBurstCount));
        OnPropertyChanged(nameof(BasicAttackBurstDelayMs));
        OnPropertyChanged(nameof(BasicAttackRandomJitterMs));
        OnPropertyChanged(nameof(SendBasicAttackAfterSkill));
        OnPropertyChanged(nameof(SkillGlobalDelayMs));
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
        SelectedPreset = AutoAttackPreset.Custom;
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
        RefreshSkillCommandStates();
    }

    private void AddTargetMob()
    {
        var mob = new TargetMobSettings { Name = "Mob" };
        Model.TargetMobs.Add(mob);
        TargetMobs.Add(new TargetMobViewModel(mob));
    }

    private void ApplySelectedPreset()
    {
        var preset = CreatePreset(SelectedPreset);
        if (preset is null)
        {
            return;
        }

        Model.IsEnabled = preset.IsEnabled;
        Model.ExecutionMode = preset.ExecutionMode;
        Model.IsTargetAcquireEnabled = preset.IsTargetAcquireEnabled;
        Model.TargetAcquireKey = preset.TargetAcquireKey;
        Model.TargetRefreshIntervalMs = preset.TargetRefreshIntervalMs;
        Model.TargetAcquireBurstCount = preset.TargetAcquireBurstCount;
        Model.TargetAcquireBurstDelayMs = preset.TargetAcquireBurstDelayMs;
        Model.BasicAttackKey = preset.BasicAttackKey;
        Model.AttackTickMs = preset.AttackTickMs;
        Model.BasicAttackBurstCount = preset.BasicAttackBurstCount;
        Model.BasicAttackBurstDelayMs = preset.BasicAttackBurstDelayMs;
        Model.BasicAttackRandomJitterMs = preset.BasicAttackRandomJitterMs;
        Model.SendBasicAttackAfterSkill = preset.SendBasicAttackAfterSkill;
        Model.SkillGlobalDelayMs = preset.SkillGlobalDelayMs;
        Model.Skills = preset.Skills;
        RefreshFromModel();
    }

    private void MoveSkillUp(object? parameter)
    {
        if (parameter is not AttackSkillViewModel skill)
        {
            return;
        }

        var index = Skills.IndexOf(skill);
        if (index <= 0)
        {
            return;
        }

        SelectedPreset = AutoAttackPreset.Custom;
        Model.Skills.RemoveAt(index);
        Model.Skills.Insert(index - 1, skill.Model);
        Skills.Move(index, index - 1);
        RebalancePriorities();
        RefreshSkillCommandStates();
    }

    private void MoveSkillDown(object? parameter)
    {
        if (parameter is not AttackSkillViewModel skill)
        {
            return;
        }

        var index = Skills.IndexOf(skill);
        if (index < 0 || index >= Skills.Count - 1)
        {
            return;
        }

        SelectedPreset = AutoAttackPreset.Custom;
        Model.Skills.RemoveAt(index);
        Model.Skills.Insert(index + 1, skill.Model);
        Skills.Move(index, index + 1);
        RebalancePriorities();
        RefreshSkillCommandStates();
    }

    private void RemoveSkill(object? parameter)
    {
        if (parameter is not AttackSkillViewModel skill)
        {
            return;
        }

        SelectedPreset = AutoAttackPreset.Custom;
        Model.Skills.Remove(skill.Model);
        Skills.Remove(skill);
        RebalancePriorities();
        RefreshSkillCommandStates();
    }

    private void RebalancePriorities()
    {
        for (var index = 0; index < Skills.Count; index++)
        {
            Skills[index].Priority = Math.Max(1, 100 - index);
        }
    }

    private void RefreshSkillCommandStates()
    {
        (MoveSkillUpCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (MoveSkillDownCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (RemoveSkillCommand as RelayCommand)?.RaiseCanExecuteChanged();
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

    private static AutoAttackSettings? CreatePreset(AutoAttackPreset preset)
    {
        return preset switch
        {
            AutoAttackPreset.WarriorCombo => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 900, 120, true, 90,
                [CreateSkill("Warrior 1", "1", 850, 0, 100), CreateSkill("Warrior 2", "2", 950, 0, 99), CreateSkill("Warrior 3", "3", 1200, 0, 98), CreateSkill("Warrior 4", "4", 1600, 0, 97)]),
            AutoAttackPreset.WarriorFarm => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 1000, 140, true, 120,
                [CreateSkill("Farm 1", "1", 1200, 0, 100), CreateSkill("Farm 2", "2", 1400, 0, 95), CreateSkill("Farm 3", "3", 1800, 0, 90)]),
            AutoAttackPreset.WarriorPk => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 650, 85, true, 70,
                [CreateSkill("Burst 1", "1", 650, 0, 100), CreateSkill("Burst 2", "2", 750, 0, 99), CreateSkill("Burst 3", "3", 950, 0, 98), CreateSkill("Finisher", "4", 1500, 0, 90)]),
            AutoAttackPreset.RogueArcher or AutoAttackPreset.RogueArcherFarm => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 850, 90, false, 70,
                [CreateSkill("Archer 3", "3", 350, 0, 100), CreateSkill("Archer 5", "5", 350, 0, 99)]),
            AutoAttackPreset.RogueArcherPk => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 700, 80, false, 55,
                [CreateSkill("3 Shot", "3", 320, 0, 100), CreateSkill("5 Shot", "5", 320, 0, 99), CreateSkill("Burst", "6", 900, 0, 90)]),
            AutoAttackPreset.RogueAssassin => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 800, 90, true, 80,
                [CreateSkill("Spike", "1", 1100, 0, 100), CreateSkill("Thrust", "2", 1000, 0, 99), CreateSkill("Pierce", "3", 900, 0, 98), CreateSkill("Cut", "4", 900, 0, 97)]),
            AutoAttackPreset.RogueAssassinPk => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 620, 75, true, 65,
                [CreateSkill("Spike", "1", 950, 0, 100), CreateSkill("Thrust", "2", 850, 0, 99), CreateSkill("Pierce", "3", 780, 0, 98), CreateSkill("Minor", "7", 420, 0, 90)]),
            AutoAttackPreset.PriestSupport => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1500, 250, false, 250,
                [CreateSkill("Debuff", "1", 9000, 450, 100), CreateSkill("Malice", "2", 12000, 450, 90)], isEnabled: false, isTargetAcquireEnabled: false, basicAttackKey: ""),
            AutoAttackPreset.PriestDebuff => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1100, 240, false, 180,
                [CreateSkill("Malice", "1", 7000, 350, 100), CreateSkill("Parasite", "2", 14000, 450, 90), CreateSkill("Torment", "3", 18000, 500, 80)], basicAttackKey: ""),
            AutoAttackPreset.MageFarm => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1200, 250, false, 220,
                [CreateSkill("Alan 1", "1", 3000, 500, 100), CreateSkill("Alan 2", "2", 3500, 500, 90), CreateSkill("Alan 3", "3", 4500, 650, 80)]),
            AutoAttackPreset.MageBoss => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1000, 180, false, 180,
                [CreateSkill("Boss 1", "1", 1800, 450, 100), CreateSkill("Boss 2", "2", 2200, 450, 95), CreateSkill("Boss 3", "3", 2800, 500, 90)]),
            AutoAttackPreset.LowCpuFarm => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1800, 450, false, 350,
                [CreateSkill("Low 1", "1", 2500, 150, 100), CreateSkill("Low 2", "2", 3500, 150, 90)]),
            _ => null
        };
    }

    private static AutoAttackSettings CreatePresetSettings(
        AutoAttackPreset preset,
        AutoAttackExecutionMode mode,
        int targetRefreshMs,
        int attackTickMs,
        bool sendBasicAfterSkill,
        int skillGlobalDelayMs,
        List<AttackSkillSettings> skills,
        bool isEnabled = true,
        bool isTargetAcquireEnabled = true,
        string basicAttackKey = "R")
    {
        return new AutoAttackSettings
        {
            Preset = preset,
            IsEnabled = isEnabled,
            ExecutionMode = mode,
            IsTargetAcquireEnabled = isTargetAcquireEnabled,
            TargetAcquireKey = "Z",
            TargetRefreshIntervalMs = targetRefreshMs,
            TargetAcquireBurstCount = preset is AutoAttackPreset.WarriorPk or AutoAttackPreset.RogueAssassinPk ? 2 : 1,
            TargetAcquireBurstDelayMs = 55,
            BasicAttackKey = basicAttackKey,
            AttackTickMs = attackTickMs,
            BasicAttackBurstCount = 1,
            BasicAttackBurstDelayMs = 35,
            BasicAttackRandomJitterMs = preset is AutoAttackPreset.LowCpuFarm ? 120 : 0,
            SendBasicAttackAfterSkill = sendBasicAfterSkill,
            SkillGlobalDelayMs = skillGlobalDelayMs,
            Skills = skills
        };
    }

    private static AttackSkillSettings CreateSkill(string name, string key, int cooldownMs, int castMs, int priority)
    {
        return new AttackSkillSettings
        {
            Name = name,
            Key = key,
            CooldownMs = cooldownMs,
            CastMs = castMs,
            Priority = priority,
            IsEnabled = true
        };
    }
}
