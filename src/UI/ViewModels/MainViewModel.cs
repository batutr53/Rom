using System.Collections.ObjectModel;
using System.Windows.Input;
using Rom.Core.Models;
using Rom.Core.Services;
using Rom.UI.Services;

namespace Rom.UI.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IProfileStore _profileStore;
    private readonly IInputRouter _inputRouter;
    private ClientViewModel? _selectedClient;
    private object? _selectedTab;
    private InputDispatchMode _selectedInputMode;

    public MainViewModel(
        AppProfile profile,
        IProfileStore profileStore,
        IWindowTargetingService targeting,
        IWindowCaptureService capture,
        ITextOcrService ocr,
        IInputRouter inputRouter,
        IInputSender inputSender,
        IInputActionQueue inputQueue,
        ISelectionOverlayService selection,
        IWindowHandlePickerService hwndPicker,
        LogViewModel log)
    {
        Profile = profile;
        _profileStore = profileStore;
        _inputRouter = inputRouter;
        Log = log;
        Log.DebugEnabled = profile.DebugEnabled;

        Clients = new ObservableCollection<ClientViewModel>(
            profile.Clients.Take(8).Select(client =>
                new ClientViewModel(client, targeting, capture, ocr, inputRouter, inputSender, inputQueue, selection, hwndPicker, log)));
        SelectedClient = Clients.FirstOrDefault();
        Monitor = new MonitorTabViewModel(Clients);
        Tabs = new ObservableCollection<object>(Clients.Cast<object>().Append(Monitor));
        SelectedTab = SelectedClient;
        UpdatePreviewActivity();

        SaveCommand = new AsyncRelayCommand(SaveAsync);
        RefreshAllCommand = new RelayCommand(() =>
        {
            foreach (var client in Clients)
            {
                client.RefreshWindows();
            }
        });
        StopAllCommand = new AsyncRelayCommand(StopAllAsync);
        SelectedInputMode = inputRouter.Mode;
    }

    public AppProfile Profile { get; }
    public LogViewModel Log { get; }
    public ObservableCollection<ClientViewModel> Clients { get; }
    public ObservableCollection<object> Tabs { get; }
    public MonitorTabViewModel Monitor { get; }
    public IEnumerable<InputDispatchMode> InputModes { get; } = Enum.GetValues<InputDispatchMode>();
    public ICommand SaveCommand { get; }
    public ICommand RefreshAllCommand { get; }
    public ICommand StopAllCommand { get; }

    public string ProfileName
    {
        get => Profile.Name;
        set
        {
            if (Profile.Name != value)
            {
                Profile.Name = value;
                OnPropertyChanged();
            }
        }
    }

    public bool DebugEnabled
    {
        get => Profile.DebugEnabled;
        set
        {
            if (Profile.DebugEnabled != value)
            {
                Profile.DebugEnabled = value;
                Log.DebugEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    public InputDispatchMode SelectedInputMode
    {
        get => _selectedInputMode;
        set
        {
            if (SetProperty(ref _selectedInputMode, value))
            {
                _inputRouter.Mode = value;
            }
        }
    }

    public ClientViewModel? SelectedClient
    {
        get => _selectedClient;
        set => SetProperty(ref _selectedClient, value);
    }

    public object? SelectedTab
    {
        get => _selectedTab;
        set
        {
            if (SetProperty(ref _selectedTab, value))
            {
                if (value is ClientViewModel client)
                {
                    SelectedClient = client;
                }

                UpdatePreviewActivity();
            }
        }
    }

    private void UpdatePreviewActivity()
    {
        foreach (var client in Clients)
        {
            client.SetPreviewActive(ReferenceEquals(client, SelectedClient));
        }
    }

    private async Task SaveAsync()
    {
        await _profileStore.SaveAsync(Profile, CancellationToken.None).ConfigureAwait(true);
        Log.Info("Ayar", $"Profil kaydedildi: {_profileStore.ProfilesDirectory}");
    }

    private async Task StopAllAsync()
    {
        foreach (var client in Clients)
        {
            await client.StopAsync().ConfigureAwait(false);
        }
    }
}

public sealed class MonitorTabViewModel
{
    public MonitorTabViewModel(IEnumerable<ClientViewModel> clients)
    {
        Clients = clients.ToList();
        PartyMembers = Clients
            .SelectMany(client => client.PartyHeal.Members.Select(member => new MonitorPartyMemberViewModel(client, member)))
            .ToList();
    }

    public string Header => "Izle";
    public bool ShowStatusDot => false;
    public IReadOnlyList<ClientViewModel> Clients { get; }
    public IReadOnlyList<MonitorPartyMemberViewModel> PartyMembers { get; }
}
