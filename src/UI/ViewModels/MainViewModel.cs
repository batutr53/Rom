using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using Rom.Core.Models;
using Rom.Core.Services;
using Rom.UI.Services;
using Rom.UI.Views;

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
        StartAllCommand = new AsyncRelayCommand(StartAllAsync);
        StopAllCommand = new AsyncRelayCommand(StopAllAsync);
        CopyClientSettingsCommand = new RelayCommand(CopyClientSettings, client => client is ClientViewModel);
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
    public ICommand StartAllCommand { get; }
    public ICommand StopAllCommand { get; }
    public ICommand CopyClientSettingsCommand { get; }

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
            await client.StopAsync().ConfigureAwait(true);
        }
    }

    private async Task StartAllAsync()
    {
        var started = 0;
        foreach (var client in Clients.Where(client => client.IsEnabled && client.Profile.Target.HasTarget))
        {
            if (!client.IsRunning)
            {
                await client.StartAsync().ConfigureAwait(true);
                started++;
            }
        }

        Log.Info("Baslat", started == 0
            ? "Baslatilacak aktif client yok"
            : $"{started} aktif client baslatildi");
    }

    private void CopyClientSettings(object? parameter)
    {
        if (parameter is not ClientViewModel source)
        {
            return;
        }

        var dialog = new CopyClientSettingsDialog(source, Clients)
        {
            Owner = Application.Current?.MainWindow
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var targets = dialog.SelectedClients.ToList();
        if (targets.Count == 0)
        {
            Log.Info("Kopya", $"{source.Name} icin secili hedef yok");
            return;
        }

        foreach (var target in targets)
        {
            CopySettings(source.Profile, target.Profile);
            target.RefreshFromProfile();
        }

        Monitor.RefreshPartyMembers();
        Log.Info("Kopya", $"{source.Name} ayarlari {targets.Count} aktif istemciye kopyalandi");
    }

    private static void CopySettings(ClientProfile source, ClientProfile target)
    {
        target.PerformanceMode = source.PerformanceMode;

        ApplyClone(source.Hp, target.Hp);
        ApplyClone(source.Mp, target.Mp);
        target.MacroSlots = Clone(source.MacroSlots);
        target.ClickSlots = Clone(source.ClickSlots);
        ApplyClone(source.AutoAttack, target.AutoAttack);
        ApplyClone(source.PartyHeal, target.PartyHeal);
        ApplyClone(source.PartyBuff, target.PartyBuff);
        target.PartyHeal.Target = target.Target;
        target.PartyBuff.Target = target.Target;
    }

    private static T Clone<T>(T value)
    {
        var json = JsonSerializer.Serialize(value);
        return JsonSerializer.Deserialize<T>(json)!;
    }

    private static void ApplyClone<T>(T source, T target)
    {
        var clone = Clone(source);
        foreach (var property in typeof(T).GetProperties().Where(p => p.CanRead && p.CanWrite))
        {
            property.SetValue(target, property.GetValue(clone));
        }
    }
}

public sealed class MonitorTabViewModel
{
    public MonitorTabViewModel(IEnumerable<ClientViewModel> clients)
    {
        Clients = clients.ToList();
        PartyMembers = new ObservableCollection<MonitorPartyMemberViewModel>();

        foreach (var client in Clients)
        {
            client.PropertyChanged += ClientOnPropertyChanged;
            client.PartyHeal.PropertyChanged += PartyHealOnPropertyChanged;
        }

        RebuildPartyMembers();
    }

    public string Header => "Izle";
    public bool ShowStatusDot => false;
    public IReadOnlyList<ClientViewModel> Clients { get; }
    public ObservableCollection<MonitorPartyMemberViewModel> PartyMembers { get; }

    public void RefreshPartyMembers()
    {
        RebuildPartyMembers();
    }

    private void ClientOnPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ClientViewModel.IsEnabled))
        {
            RebuildPartyMembers();
        }
    }

    private void PartyHealOnPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PartyHealViewModel.IsEnabled))
        {
            RebuildPartyMembers();
        }
    }

    private void RebuildPartyMembers()
    {
        foreach (var member in PartyMembers)
        {
            member.Dispose();
        }

        PartyMembers.Clear();

        foreach (var client in Clients.Where(client => client.IsEnabled && client.PartyHeal.IsEnabled))
        {
            foreach (var member in client.PartyHeal.Members)
            {
                PartyMembers.Add(new MonitorPartyMemberViewModel(client, member));
            }
        }
    }
}
