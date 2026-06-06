using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using Rom.Core.Models;
using Rom.Core.Services;

namespace Rom.UI.ViewModels;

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
        await _service.StopAsync().ConfigureAwait(false);
        UpdateRunning(false);
    }

    public void NotifyTargetChanged()
    {
        OnPropertyChanged(nameof(LastMessage));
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
        IsRunning = running;
    }
}
