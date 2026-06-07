using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;

namespace BabeMacro.UI.ViewModels;

public sealed class PartyBuffViewModel : ObservableObject
{
    private readonly IPartyBuffService _service;
    private readonly ILogSink _log;
    private bool _isRunning;
    private string _lastMessage = "Hazir";

    public PartyBuffViewModel(
        PartyBuffSettings settings,
        IPartyBuffService service,
        ILogSink log)
    {
        Settings = settings;
        _service = service;
        _log = log;
        Members = new ObservableCollection<PartyBuffMemberViewModel>(
            Settings.Members.OrderBy(m => m.Index).Take(8).Select(m => new PartyBuffMemberViewModel(m)));
        Modes = Enum.GetValues<PartyBuffMode>();
        StartCommand = new RelayCommand(Start, () => !IsRunning);
        StopCommand = new AsyncRelayCommand(StopAsync, () => IsRunning);
    }

    public PartyBuffSettings Settings { get; }
    public ObservableCollection<PartyBuffMemberViewModel> Members { get; }
    public IEnumerable<PartyBuffMode> Modes { get; }
    public ICommand StartCommand { get; }
    public ICommand StopCommand { get; }
    public bool ShowStatusDot => false;
    public string Header => "Parti Buff";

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

    public string BuffKey
    {
        get => Settings.BuffKey;
        set
        {
            if (Settings.BuffKey != value)
            {
                Settings.BuffKey = value;
                OnPropertyChanged();
            }
        }
    }

    public string AcKey
    {
        get => Settings.AcKey;
        set
        {
            if (Settings.AcKey != value)
            {
                Settings.AcKey = value;
                OnPropertyChanged();
            }
        }
    }

    public int IntervalSeconds
    {
        get => Settings.IntervalSeconds;
        set
        {
            if (Settings.IntervalSeconds != value)
            {
                Settings.IntervalSeconds = value;
                OnPropertyChanged();
            }
        }
    }

    public double CycleIntervalMinutes
    {
        get => Settings.CycleIntervalMinutes;
        set
        {
            var normalized = Math.Max(0.1, value);
            if (Math.Abs(Settings.CycleIntervalMinutes - normalized) > 0.001)
            {
                Settings.CycleIntervalMinutes = normalized;
                Settings.IntervalSeconds = (int)Math.Round(normalized * 60);
                OnPropertyChanged();
                OnPropertyChanged(nameof(IntervalSeconds));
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

    public int BuffCastDelayMs
    {
        get => Settings.BuffCastDelayMs;
        set
        {
            if (Settings.BuffCastDelayMs != value)
            {
                Settings.BuffCastDelayMs = value;
                OnPropertyChanged();
            }
        }
    }

    public double BuffCastSeconds
    {
        get => Settings.BuffCastDelayMs / 1000.0;
        set
        {
            var ms = (int)Math.Round(Math.Max(0, value) * 1000);
            if (Settings.BuffCastDelayMs != ms)
            {
                Settings.BuffCastDelayMs = ms;
                OnPropertyChanged();
                OnPropertyChanged(nameof(BuffCastDelayMs));
            }
        }
    }

    public int AcCastDelayMs
    {
        get => Settings.AcCastDelayMs;
        set
        {
            if (Settings.AcCastDelayMs != value)
            {
                Settings.AcCastDelayMs = value;
                OnPropertyChanged();
            }
        }
    }

    public double AcCastSeconds
    {
        get => Settings.AcCastDelayMs / 1000.0;
        set
        {
            var ms = (int)Math.Round(Math.Max(0, value) * 1000);
            if (Settings.AcCastDelayMs != ms)
            {
                Settings.AcCastDelayMs = ms;
                OnPropertyChanged();
                OnPropertyChanged(nameof(AcCastDelayMs));
            }
        }
    }

    public double SkillCooldownSeconds
    {
        get => Math.Max(Settings.BuffCastDelayMs, Settings.AcCastDelayMs) / 1000.0;
        set
        {
            var ms = (int)Math.Round(Math.Max(0, value) * 1000);
            if (Settings.BuffCastDelayMs != ms || Settings.AcCastDelayMs != ms)
            {
                Settings.BuffCastDelayMs = ms;
                Settings.AcCastDelayMs = ms;
                OnPropertyChanged();
                OnPropertyChanged(nameof(BuffCastDelayMs));
                OnPropertyChanged(nameof(BuffCastSeconds));
                OnPropertyChanged(nameof(AcCastDelayMs));
                OnPropertyChanged(nameof(AcCastSeconds));
            }
        }
    }

    public PartyBuffMode Mode
    {
        get => Settings.Mode;
        set
        {
            if (Settings.Mode != value)
            {
                Settings.Mode = value;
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
        OnPropertyChanged(nameof(BuffKey));
        OnPropertyChanged(nameof(AcKey));
        OnPropertyChanged(nameof(IntervalSeconds));
        OnPropertyChanged(nameof(CycleIntervalMinutes));
        OnPropertyChanged(nameof(SelectionDelayMs));
        OnPropertyChanged(nameof(BuffCastDelayMs));
        OnPropertyChanged(nameof(BuffCastSeconds));
        OnPropertyChanged(nameof(AcCastDelayMs));
        OnPropertyChanged(nameof(AcCastSeconds));
        OnPropertyChanged(nameof(SkillCooldownSeconds));
        OnPropertyChanged(nameof(Mode));
        Members.Clear();
        foreach (var member in Settings.Members.OrderBy(m => m.Index).Take(8))
        {
            Members.Add(new PartyBuffMemberViewModel(member));
        }
    }

    private void Start()
    {
        Settings.IsEnabled = true;
        IsEnabled = true;
        _service.Start(Settings, UpdateStatuses);
        UpdateRunning(_service.IsRunning);
    }

    private void UpdateStatuses(IReadOnlyList<PartyBuffStatus> statuses, string message)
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
