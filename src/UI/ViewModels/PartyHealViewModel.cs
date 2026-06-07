using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using BabeMacro.UI.Services;

namespace BabeMacro.UI.ViewModels;

public sealed class PartyHealViewModel : ObservableObject
{
    private readonly IWindowTargetingService _targeting;
    private readonly IWindowCaptureService _capture;
    private readonly ISelectionOverlayService _selection;
    private readonly IPartyHealService _service;
    private readonly ILogSink _log;
    private bool _isRunning;
    private string _lastMessage = "Hazir";

    public PartyHealViewModel(
        PartyHealSettings settings,
        IWindowTargetingService targeting,
        IWindowCaptureService capture,
        ISelectionOverlayService selection,
        IPartyHealService service,
        ILogSink log)
    {
        Settings = settings;
        _targeting = targeting;
        _capture = capture;
        _selection = selection;
        _service = service;
        _log = log;

        var members = new List<PartyMemberHealViewModel>();
        foreach (var member in Settings.Members.OrderBy(m => m.Index).Take(8))
        {
            PartyMemberHealViewModel? vm = null;
            vm = new PartyMemberHealViewModel(
                member,
                new AsyncRelayCommand(() => PickAreaAsync(vm!)),
                new AsyncRelayCommand(() => TestReadAsync(vm!)));
            members.Add(vm);
        }

        Members = new ObservableCollection<PartyMemberHealViewModel>(members);
        StartCommand = new RelayCommand(Start, () => !IsRunning);
        StopCommand = new AsyncRelayCommand(StopAsync, () => IsRunning);
    }

    public PartyHealSettings Settings { get; }
    public ObservableCollection<PartyMemberHealViewModel> Members { get; }
    public ICommand StartCommand { get; }
    public ICommand StopCommand { get; }
    public bool ShowStatusDot => false;
    public string Header => "Parti Heal";

    public bool IsEnabled
    {
        get => Settings.IsEnabled;
        set
        {
            if (Settings.IsEnabled != value)
            {
                Settings.IsEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    public string HealKey
    {
        get => Settings.HealKey;
        set
        {
            if (Settings.HealKey != value)
            {
                Settings.HealKey = value;
                OnPropertyChanged();
            }
        }
    }

    public int GlobalThresholdPercent
    {
        get => Settings.GlobalThresholdPercent;
        set
        {
            if (Settings.GlobalThresholdPercent != value)
            {
                Settings.GlobalThresholdPercent = value;
                OnPropertyChanged();
            }
        }
    }

    public int ScanIntervalMs
    {
        get => Settings.ScanIntervalMs;
        set
        {
            if (Settings.ScanIntervalMs != value)
            {
                Settings.ScanIntervalMs = value;
                OnPropertyChanged();
            }
        }
    }

    public int SelectionDelayMs
    {
        get => Settings.SelectionDelayMs;
        set
        {
            if (Settings.SelectionDelayMs != value)
            {
                Settings.SelectionDelayMs = value;
                OnPropertyChanged();
            }
        }
    }

    public int HealCooldownMs
    {
        get => Settings.HealCooldownMs;
        set
        {
            if (Settings.HealCooldownMs != value)
            {
                Settings.HealCooldownMs = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                (StartCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (StopCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string LastMessage
    {
        get => _lastMessage;
        private set => SetProperty(ref _lastMessage, value);
    }

    public async Task StopAsync()
    {
        await _service.StopAsync().ConfigureAwait(true);
        UpdateRunning(false);
    }

    public void NotifyTargetChanged()
    {
        OnPropertyChanged(nameof(LastMessage));
    }

    public void RefreshFromModel()
    {
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(HealKey));
        OnPropertyChanged(nameof(GlobalThresholdPercent));
        OnPropertyChanged(nameof(ScanIntervalMs));
        OnPropertyChanged(nameof(SelectionDelayMs));
        OnPropertyChanged(nameof(HealCooldownMs));
        Members.Clear();
        foreach (var member in Settings.Members.OrderBy(m => m.Index).Take(8))
        {
            PartyMemberHealViewModel? vm = null;
            vm = new PartyMemberHealViewModel(
                member,
                new AsyncRelayCommand(() => PickAreaAsync(vm!)),
                new AsyncRelayCommand(() => TestReadAsync(vm!)));
            Members.Add(vm);
        }
    }

    private void Start()
    {
        Settings.IsEnabled = true;
        IsEnabled = true;
        _service.Start(Settings, UpdateStatuses);
        UpdateRunning(_service.IsRunning);
    }

    private async Task PickAreaAsync(PartyMemberHealViewModel member)
    {
        if (!TryResolveTarget(out var target))
        {
            return;
        }

        var rect = await _selection.PickRectangleAsync(target, member.Model.Area).ConfigureAwait(true);
        if (rect is not { IsEmpty: false } selected)
        {
            return;
        }

        member.SetArea(selected);
        try
        {
            using var frame = _capture.Capture(target);
            member.SetReferenceColor(BarReadHelper.SampleLeadingColor(frame, selected));
        }
        catch (Exception ex)
        {
            _log.Error("Parti Heal", "Alan rengi okunamadi", ex);
        }
    }

    private Task TestReadAsync(PartyMemberHealViewModel member)
    {
        if (!TryResolveTarget(out var target))
        {
            return Task.CompletedTask;
        }

        if (member.Model.Area.IsEmpty)
        {
            member.UpdateStatus(new PartyMemberHpStatus
            {
                Index = member.Index,
                Status = "Alan sec"
            });
            LastMessage = $"Uye {member.Index} icin alan sec";
            return Task.CompletedTask;
        }

        try
        {
            using var frame = _capture.Capture(target);
            var percent = (int)Math.Round(Math.Clamp(BarReadHelper.EstimateFillPercent(frame, member.Model), 0, 100));
            member.UpdateStatus(new PartyMemberHpStatus
            {
                Index = member.Index,
                CurrentHpPercent = percent,
                Status = percent <= ResolveThreshold(member.Model) ? "Dusuk" : "Tamam"
            });
            LastMessage = $"Uye {member.Index} HP {percent}%";
        }
        catch (Exception ex)
        {
            _log.Error("Parti Heal", "HP test okuma basarisiz", ex);
            LastMessage = ex.Message;
        }

        return Task.CompletedTask;
    }

    private int ResolveThreshold(PartyMemberHealSettings member)
    {
        return Math.Clamp(member.ThresholdPercent > 0 ? member.ThresholdPercent : Settings.GlobalThresholdPercent, 1, 100);
    }

    private bool TryResolveTarget(out WindowTarget target)
    {
        if (_targeting.TryGetTargetFromSnapshot(Settings.Target, out target))
        {
            Settings.Target.Update(target);
            return true;
        }

        MessageBox.Show("Once client icin pencere sec.", "BabeMacro", MessageBoxButton.OK, MessageBoxImage.Information);
        return false;
    }

    private void UpdateStatuses(IReadOnlyList<PartyMemberHpStatus> statuses, string message)
    {
        var dispatcher = Application.Current.Dispatcher;
        if (!dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => UpdateStatuses(statuses, message));
            return;
        }

        foreach (var status in statuses)
        {
            var member = Members.FirstOrDefault(item => item.Index == status.Index);
            member?.UpdateStatus(status);
        }

        LastMessage = message;
        UpdateRunning(_service.IsRunning);
    }

    private void UpdateRunning(bool running)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => UpdateRunning(running));
            return;
        }

        IsRunning = running;
    }
}
