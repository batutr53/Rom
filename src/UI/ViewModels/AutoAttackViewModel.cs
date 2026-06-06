using System.Collections.ObjectModel;
using System.Windows.Input;
using Rom.Core.Models;

namespace Rom.UI.ViewModels;

public sealed class AutoAttackViewModel : ObservableObject
{
    public AutoAttackViewModel(AutoAttackSettings model)
    {
        Model = model;
        Skills = new ObservableCollection<AttackSkillViewModel>(model.Skills.Select(skill => new AttackSkillViewModel(skill)));
        TargetMobs = new ObservableCollection<TargetMobViewModel>(model.TargetMobs.Select(mob => new TargetMobViewModel(mob)));
        AddSkillCommand = new RelayCommand(AddSkill);
        AddTargetMobCommand = new RelayCommand(AddTargetMob);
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
}
