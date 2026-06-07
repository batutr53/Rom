using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using MacroApp.Licensing.Client.LicenseGate;
using MacroApp.Licensing.Client.SessionManager;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using BabeMacro.UI.Services;
using BabeMacro.UI.Views;

namespace BabeMacro.UI.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IProfileStore _profileStore;
    private readonly IWindowTargetingService _targeting;
    private readonly IWindowCaptureService _capture;
    private readonly ITextOcrService _ocr;
    private readonly IInputRouter _inputRouter;
    private readonly IInputSender _inputSender;
    private readonly IInputActionQueue _inputQueue;
    private readonly ISelectionOverlayService _selection;
    private readonly IWindowHandlePickerService _hwndPicker;
    private readonly LicensingRuntime _licensing;
    private readonly ILicenseGate _licenseGate;
    private ClientViewModel? _selectedClient;
    private object? _selectedTab;
    private InputDispatchMode _selectedInputMode;
    private string _clientEntitlementText = "Client hakki kontrol ediliyor.";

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
        LogViewModel log,
        LicensingRuntime licensing)
    {
        Profile = profile;
        _profileStore = profileStore;
        _targeting = targeting;
        _capture = capture;
        _ocr = ocr;
        _inputRouter = inputRouter;
        _inputSender = inputSender;
        _inputQueue = inputQueue;
        _selection = selection;
        _hwndPicker = hwndPicker;
        _licensing = licensing;
        _licenseGate = licensing.Gate;
        Log = log;
        Log.DebugEnabled = profile.DebugEnabled;
        _licenseGate.LicenseInvalidated += LicenseGateOnInvalidated;

        Clients = new ObservableCollection<ClientViewModel>(
            profile.Clients
                .OrderBy(client => client.Index)
                .Take(3)
                .Select(CreateClientViewModel));
        SelectedClient = Clients.FirstOrDefault();
        Monitor = new MonitorTabViewModel(Clients);
        Account = new AccountTabViewModel(licensing, log, StopAllAsync, RefreshClientEntitlementAsync);
        Tabs = new ObservableCollection<object>(Clients.Cast<object>().Append(Monitor).Append(Account));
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
        AddClientCommand = new AsyncRelayCommand(AddClientAsync);
        CopyClientSettingsCommand = new RelayCommand(CopyClientSettings, client => client is ClientViewModel);
        SelectedInputMode = inputRouter.Mode;
        _ = RefreshClientEntitlementAsync();
    }

    public AppProfile Profile { get; }
    public LogViewModel Log { get; }
    public ObservableCollection<ClientViewModel> Clients { get; }
    public ObservableCollection<object> Tabs { get; }
    public MonitorTabViewModel Monitor { get; }
    public AccountTabViewModel Account { get; }
    public IEnumerable<InputDispatchMode> InputModes { get; } = Enum.GetValues<InputDispatchMode>();
    public ICommand SaveCommand { get; }
    public ICommand RefreshAllCommand { get; }
    public ICommand StartAllCommand { get; }
    public ICommand StopAllCommand { get; }
    public ICommand AddClientCommand { get; }
    public ICommand CopyClientSettingsCommand { get; }

    public string ClientEntitlementText
    {
        get => _clientEntitlementText;
        private set => SetProperty(ref _clientEntitlementText, value);
    }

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

    private async Task AddClientAsync()
    {
        var session = await _licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true);
        var maxClients = GetEffectiveMaxClients(session);
        if (Clients.Count >= maxClients)
        {
            const string message = "Bu lisans en fazla 3 client destekler. Sinirsiz client icin 30 gunluk paket/key gerekir.";
            Log.Info("Lisans", message);
            MessageBox.Show(message, "Paket yukseltme gerekli", MessageBoxButton.OK, MessageBoxImage.Information);
            await RefreshClientEntitlementAsync().ConfigureAwait(true);
            return;
        }

        var profile = GetOrCreateNextClientProfile();
        var client = CreateClientViewModel(profile);
        Clients.Add(client);
        Monitor.AddClient(client);
        Tabs.Insert(Clients.Count - 1, client);
        SelectedClient = client;
        SelectedTab = client;
        UpdatePreviewActivity();
        await RefreshClientEntitlementAsync().ConfigureAwait(true);
        Log.Info("Client", $"{client.Name} eklendi.");
    }

    private ClientProfile GetOrCreateNextClientProfile()
    {
        var ordered = Profile.Clients.OrderBy(client => client.Index).ToList();
        if (Clients.Count < ordered.Count)
        {
            return ordered[Clients.Count];
        }

        var nextIndex = Profile.Clients.Count == 0 ? 1 : Profile.Clients.Max(client => client.Index) + 1;
        var profile = ClientProfile.CreateDefault(nextIndex);
        Profile.Clients.Add(profile);
        return profile;
    }

    private ClientViewModel CreateClientViewModel(ClientProfile client)
    {
        return new ClientViewModel(client, _targeting, _capture, _ocr, _inputRouter, _inputSender, _inputQueue, _selection, _hwndPicker, Log, _licenseGate);
    }

    private async Task RefreshClientEntitlementAsync()
    {
        var session = await _licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true);
        var maxClients = GetEffectiveMaxClients(session);
        ClientEntitlementText = maxClients == int.MaxValue
            ? "Client hakki: sinirsiz"
            : $"Client hakki: {Clients.Count}/{maxClients}";
    }

    private static int GetEffectiveMaxClients(ClientLicenseSession? session)
    {
        return session?.EffectiveMaxClients(DateTimeOffset.UtcNow) ?? 3;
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
        var gate = await _licenseGate.EnsureCanRunAsync("Macro.Start", CancellationToken.None).ConfigureAwait(true);
        if (!gate.Allowed)
        {
            Log.Error("Lisans", gate.Reason, new InvalidOperationException(gate.Reason));
            return;
        }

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

    private void LicenseGateOnInvalidated(object? sender, LicenseGateInvalidatedEventArgs e)
    {
        Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            Log.Error("Lisans", $"Lisans doğrulanamadı: {e.Reason}", new InvalidOperationException(e.Reason));
            await StopAllAsync().ConfigureAwait(true);
        });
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
        Log.Info("Kopya", $"{source.Name} ayarlari {targets.Count} aktif clienta kopyalandi");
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
    private readonly List<ClientViewModel> _clients;

    public MonitorTabViewModel(IEnumerable<ClientViewModel> clients)
    {
        _clients = clients.ToList();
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
    public IReadOnlyList<ClientViewModel> Clients => _clients;
    public ObservableCollection<MonitorPartyMemberViewModel> PartyMembers { get; }

    public void AddClient(ClientViewModel client)
    {
        _clients.Add(client);
        client.PropertyChanged += ClientOnPropertyChanged;
        client.PartyHeal.PropertyChanged += PartyHealOnPropertyChanged;
        RebuildPartyMembers();
    }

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
