using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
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
    private bool _isWindowMoveActive;
    private string _lastSmartPerformanceSignature = string.Empty;
    private ClientPerformancePreset _selectedClientPerformancePreset = ClientPerformancePreset.CokluClient;
    private string _clientEntitlementText = "Client hakki kontrol ediliyor.";
    private string _selectedClientGroup = "Farm";
    private PresetLibraryItemViewModel? _selectedPresetLibraryItem;
    private string _profileBackupSummary = "Profil yedegi alinmadi.";
    private string _setupWizardSummary = "Kurulum sihirbazi bekliyor.";
    private static readonly JsonSerializerOptions ProfileJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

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
        LicensingRuntime licensing,
        GameModuleDefinition selectedModule)
    {
        Profile = profile;
        SelectedModule = selectedModule;
        RuntimePlan = GameModuleRuntimeService.BuildPlan(selectedModule);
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
        EnsureProfileGroups();

        var initialMaxClients = ResolveInitialMaxClients();
        Clients = new ObservableCollection<ClientViewModel>(
            profile.Clients
                .OrderBy(client => client.Index)
                .Take(Math.Min(profile.Clients.Count, initialMaxClients))
                .Select(CreateClientViewModel));
        SelectedClient = Clients.FirstOrDefault();
        ClientGroupNames = new ObservableCollection<string>(Profile.ClientGroups.Select(group => group.Name).Distinct(StringComparer.OrdinalIgnoreCase));
        SelectedClientGroup = ClientGroupNames.FirstOrDefault() ?? "Farm";
        AvailablePresets = new ObservableCollection<PresetLibraryItemViewModel>();
        RebuildPresetLibrary();
        SelectedPresetLibraryItem = AvailablePresets.FirstOrDefault();
        ProfileBackups = [];
        ProfileHealthItems = [];
        Monitor = new MonitorTabViewModel(Clients);
        Account = new AccountTabViewModel(licensing, log, StopAllAsync, RefreshClientEntitlementAsync, ExportDiagnosticsAsync);
        Tabs = new ObservableCollection<object>(Clients.Cast<object>());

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
        EmergencyStopCommand = new AsyncRelayCommand(EmergencyStopAsync);
        AddClientCommand = new AsyncRelayCommand(AddClientAsync);
        DuplicateClientCommand = new AsyncRelayCommand(DuplicateClientAsync, client => client is ClientViewModel);
        RemoveClientCommand = new AsyncRelayCommand(RemoveClientAsync, client => client is ClientViewModel && Clients.Count > 1);
        MoveClientUpCommand = new RelayCommand(MoveClientUp, client => client is ClientViewModel candidate && Clients.IndexOf(candidate) > 0);
        MoveClientDownCommand = new RelayCommand(MoveClientDown, client => client is ClientViewModel candidate && Clients.IndexOf(candidate) >= 0 && Clients.IndexOf(candidate) < Clients.Count - 1);
        ApplyModuleDefaultsToSelectedCommand = new RelayCommand(ApplyModuleDefaultsToSelected, () => SelectedClient is not null);
        ApplyModuleDefaultsToAllCommand = new RelayCommand(ApplyModuleDefaultsToAll, () => Clients.Count > 0);
        ExportProfileCommand = new AsyncRelayCommand(ExportProfileAsync);
        ImportProfileCommand = new AsyncRelayCommand(ImportProfileAsync);
        ExportClientPresetCommand = new AsyncRelayCommand(ExportClientPresetAsync, () => SelectedClient is not null);
        ImportClientPresetCommand = new AsyncRelayCommand(ImportClientPresetAsync, () => SelectedClient is not null);
        ApplyLibraryPresetCommand = new RelayCommand(ApplyLibraryPreset, () => SelectedClient is not null && SelectedPresetLibraryItem is not null);
        RunSetupWizardCommand = new AsyncRelayCommand(RunSetupWizardAsync, () => SelectedClient is not null);
        RunFullSetupWizardCommand = new AsyncRelayCommand(RunFullSetupWizardAsync, () => Clients.Count > 0);
        CreateProfileBackupCommand = new AsyncRelayCommand(CreateProfileBackupAsync);
        RestoreLatestProfileBackupCommand = new AsyncRelayCommand(RestoreLatestProfileBackupAsync);
        RestoreSelectedProfileBackupCommand = new AsyncRelayCommand(RestoreSelectedProfileBackupAsync, () => ProfileHistory?.SelectedBackup is not null);
        RefreshProfileBackupsCommand = new RelayCommand(RefreshProfileBackups);
        RefreshProfileHealthCommand = new RelayCommand(RefreshProfileHealth);
        AutoFixProfileHealthCommand = new RelayCommand(AutoFixProfileHealth);
        DisableTargetlessClientsCommand = new RelayCommand(DisableTargetlessClients, () => Clients.Any(client => client.IsEnabled && !client.Profile.Target.HasTarget));
        DiffSelectedProfileBackupCommand = new RelayCommand(DiffSelectedProfileBackup, () => ProfileHistory?.SelectedBackup is not null);
        RefreshQaCenterCommand = new RelayCommand(RefreshQaCenter);
        ExportQaProfilesCommand = new AsyncRelayCommand(ExportQaProfilesAsync);
        ExportModuleManifestCommand = new RelayCommand(ExportModuleManifest);
        ApplyProfileTemplateCommand = new AsyncRelayCommand(ApplySelectedProfileTemplateAsync, () => QaCenter?.SelectedTemplate is not null);
        OpenProfileBackupFolderCommand = new RelayCommand(OpenProfileBackupFolder);
        SaveClientTemplateCommand = new RelayCommand(SaveSelectedClientTemplate, () => SelectedClient is not null);
        ApplyClientTemplateCommand = new RelayCommand(ApplyClientTemplateToSelected, () => SelectedClient is not null && Profile.ClientTemplate is not null);
        EditGameModuleCommand = new RelayCommand(EditGameModule);
        SelectedClientPerformancePreset = RuntimePlan.PerformancePreset;
        ApplyPerformancePresetToSelectedCommand = new RelayCommand(ApplyPerformancePresetToSelected, () => SelectedClient is not null);
        ApplyPerformancePresetToAllCommand = new RelayCommand(ApplyPerformancePresetToAll, () => Clients.Count > 0);
        ApplySmartPerformanceCommand = new RelayCommand(() => ApplySmartPerformance(force: true), () => Clients.Count > 0);
        StartSelectedGroupCommand = new AsyncRelayCommand(StartSelectedGroupAsync, () => Clients.Any(client => IsInSelectedGroup(client)));
        StopSelectedGroupCommand = new AsyncRelayCommand(StopSelectedGroupAsync, () => Clients.Any(client => IsInSelectedGroup(client)));
        EnableSelectedGroupCommand = new RelayCommand(() => SetSelectedGroupEnabled(true), () => Clients.Any(client => IsInSelectedGroup(client)));
        DisableSelectedGroupCommand = new RelayCommand(() => SetSelectedGroupEnabled(false), () => Clients.Any(client => IsInSelectedGroup(client)));
        CopyClientSettingsCommand = new RelayCommand(CopyClientSettings, client => client is ClientViewModel);
        PresetLibrary = new PresetLibraryTabViewModel(AvailablePresets, ApplyPresetItemToSelected, ApplyPresetItemToAll, SaveSelectedClientAsUserPreset, DeleteUserPreset);
        Onboarding = new OnboardingTabViewModel(BuildOnboardingSteps(), () => $"{SelectedModule.DisplayName} / {SelectedClient?.Name ?? "Client secilmedi"} / {SetupWizardSummary}", new RelayCommand(RefreshOnboarding), RunFullSetupWizardCommand);
        QaCenter = new QaCenterTabViewModel(
            GameModulePackService.DescribeAll(),
            ProfileTemplateCatalogService.GetTemplates(),
            RefreshQaCenterCommand,
            ExportQaProfilesCommand,
            ExportModuleManifestCommand,
            ApplyProfileTemplateCommand,
            AutoFixProfileHealthCommand,
            SaveClientTemplateCommand,
            DisableTargetlessClientsCommand,
            ApplySmartPerformanceCommand);
        ProfileHistory = new ProfileHistoryTabViewModel(
            ProfileBackups,
            ProfileHealthItems,
            CreateProfileBackupCommand,
            RestoreSelectedProfileBackupCommand,
            RefreshProfileBackupsCommand,
            OpenProfileBackupFolderCommand,
            RefreshProfileHealthCommand,
            AutoFixProfileHealthCommand,
            DiffSelectedProfileBackupCommand,
            RefreshProfileBackups);
        Tabs.Add(Onboarding);
        Tabs.Add(QaCenter);
        Tabs.Add(PresetLibrary);
        Tabs.Add(ProfileHistory);
        Tabs.Add(Monitor);
        Tabs.Add(Account);
        SelectedTab = SelectedClient;
        UpdatePreviewActivity();
        RefreshProfileBackups();
        RefreshProfileHealth();
        SelectedInputMode = Enum.TryParse<InputDispatchMode>(Profile.GameModule?.RecommendedInputMode, out var moduleInputMode)
            ? moduleInputMode
            : inputRouter.Mode;
        ApplySmartPerformance(force: false);
        RefreshQaCenter();
        _ = RefreshClientEntitlementAsync();
    }

    public AppProfile Profile { get; }
    public GameModuleDefinition SelectedModule { get; }
    public GameModuleRuntimePlan RuntimePlan { get; }
    public LogViewModel Log { get; }
    public ObservableCollection<ClientViewModel> Clients { get; }
    public ObservableCollection<object> Tabs { get; }
    public ObservableCollection<string> ClientGroupNames { get; }
    public ObservableCollection<PresetLibraryItemViewModel> AvailablePresets { get; }
    public ObservableCollection<ProfileBackupItemViewModel> ProfileBackups { get; }
    public ObservableCollection<ProfileHealthItemViewModel> ProfileHealthItems { get; }
    public PresetLibraryTabViewModel PresetLibrary { get; }
    public OnboardingTabViewModel Onboarding { get; }
    public ProfileHistoryTabViewModel ProfileHistory { get; }
    public QaCenterTabViewModel QaCenter { get; }
    public MonitorTabViewModel Monitor { get; }
    public AccountTabViewModel Account { get; }
    public IEnumerable<InputDispatchMode> InputModes { get; } = Enum.GetValues<InputDispatchMode>();
    public IEnumerable<UiPerformanceMode> UiPerformanceModes { get; } = Enum.GetValues<UiPerformanceMode>();
    public IEnumerable<ClientPerformancePreset> ClientPerformancePresets { get; } = Enum.GetValues<ClientPerformancePreset>();
    public ICommand SaveCommand { get; }
    public ICommand RefreshAllCommand { get; }
    public ICommand StartAllCommand { get; }
    public ICommand StopAllCommand { get; }
    public ICommand EmergencyStopCommand { get; }
    public ICommand AddClientCommand { get; }
    public ICommand DuplicateClientCommand { get; }
    public ICommand RemoveClientCommand { get; }
    public ICommand MoveClientUpCommand { get; }
    public ICommand MoveClientDownCommand { get; }
    public ICommand ApplyModuleDefaultsToSelectedCommand { get; }
    public ICommand ApplyModuleDefaultsToAllCommand { get; }
    public ICommand ExportProfileCommand { get; }
    public ICommand ImportProfileCommand { get; }
    public ICommand ExportClientPresetCommand { get; }
    public ICommand ImportClientPresetCommand { get; }
    public ICommand ApplyLibraryPresetCommand { get; }
    public ICommand RunSetupWizardCommand { get; }
    public ICommand RunFullSetupWizardCommand { get; }
    public ICommand CreateProfileBackupCommand { get; }
    public ICommand RestoreLatestProfileBackupCommand { get; }
    public ICommand RestoreSelectedProfileBackupCommand { get; }
    public ICommand RefreshProfileBackupsCommand { get; }
    public ICommand RefreshProfileHealthCommand { get; }
    public ICommand AutoFixProfileHealthCommand { get; }
    public ICommand DisableTargetlessClientsCommand { get; }
    public ICommand DiffSelectedProfileBackupCommand { get; }
    public ICommand RefreshQaCenterCommand { get; }
    public ICommand ExportQaProfilesCommand { get; }
    public ICommand ExportModuleManifestCommand { get; }
    public ICommand ApplyProfileTemplateCommand { get; }
    public ICommand OpenProfileBackupFolderCommand { get; }
    public ICommand SaveClientTemplateCommand { get; }
    public ICommand ApplyClientTemplateCommand { get; }
    public ICommand EditGameModuleCommand { get; }
    public ICommand ApplyPerformancePresetToSelectedCommand { get; }
    public ICommand ApplyPerformancePresetToAllCommand { get; }
    public ICommand ApplySmartPerformanceCommand { get; }
    public ICommand StartSelectedGroupCommand { get; }
    public ICommand StopSelectedGroupCommand { get; }
    public ICommand EnableSelectedGroupCommand { get; }
    public ICommand DisableSelectedGroupCommand { get; }
    public ICommand CopyClientSettingsCommand { get; }
    public string WindowTitle => $"BabeMacro - {SelectedModule.DisplayName}";
    public string ModuleName => SelectedModule.DisplayName;
    public string ModuleStatus => SelectedModule.Status;
    public string ModuleSubtitle => SelectedModule.Subtitle;
    public string ModuleSummary => $"{SelectedModule.Status} / {SelectedModule.Subtitle}";
    public string ModuleNotes => Profile.GameModule?.Notes ?? SelectedModule.Description;
    public string RuntimeSummary => RuntimePlan.Summary;
    public string GroupOverview => $"Grup: {SelectedClientGroup} / {Clients.Count(IsInSelectedGroup)} client";
    public string ClientTemplateSummary => Profile.ClientTemplate is null ? "Client template yok" : $"Template: {Profile.ClientTemplate.Name}";

    public string ProfileBackupSummary
    {
        get => _profileBackupSummary;
        private set => SetProperty(ref _profileBackupSummary, value);
    }

    public string SetupWizardSummary
    {
        get => _setupWizardSummary;
        private set => SetProperty(ref _setupWizardSummary, value);
    }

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

    public ClientPerformancePreset SelectedClientPerformancePreset
    {
        get => _selectedClientPerformancePreset;
        set => SetProperty(ref _selectedClientPerformancePreset, value);
    }

    public UiPerformanceMode SelectedUiPerformanceMode
    {
        get => Profile.UiPerformanceMode;
        set
        {
            if (Profile.UiPerformanceMode != value)
            {
                Profile.UiPerformanceMode = value;
                foreach (var client in Clients)
                {
                    client.RefreshUiPerformanceMode();
                }

                OnPropertyChanged();
                RefreshProfileHealth();
                Log.Info("Performans", $"UI modu {value} olarak ayarlandi.");
            }
        }
    }

    public bool SmartPerformanceEnabled
    {
        get => Profile.SmartPerformanceEnabled;
        set
        {
            if (Profile.SmartPerformanceEnabled != value)
            {
                Profile.SmartPerformanceEnabled = value;
                OnPropertyChanged();
                ApplySmartPerformance(force: false);
                Log.Info("Performans", value ? "Akilli performans acildi." : "Akilli performans kapatildi.");
            }
        }
    }

    public string SelectedClientGroup
    {
        get => _selectedClientGroup;
        set
        {
            if (SetProperty(ref _selectedClientGroup, string.IsNullOrWhiteSpace(value) ? "Farm" : value))
            {
                OnPropertyChanged(nameof(GroupOverview));
                RaiseGroupCommandStates();
            }
        }
    }

    public PresetLibraryItemViewModel? SelectedPresetLibraryItem
    {
        get => _selectedPresetLibraryItem;
        set
        {
            if (SetProperty(ref _selectedPresetLibraryItem, value))
            {
                (ApplyLibraryPresetCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public ClientViewModel? SelectedClient
    {
        get => _selectedClient;
        set
        {
            if (SetProperty(ref _selectedClient, value))
            {
                (ApplyModuleDefaultsToSelectedCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (ExportClientPresetCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (ImportClientPresetCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (ApplyLibraryPresetCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (RunSetupWizardCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (MoveClientUpCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (MoveClientDownCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (SaveClientTemplateCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (ApplyClientTemplateCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (ApplyPerformancePresetToSelectedCommand as RelayCommand)?.RaiseCanExecuteChanged();
                Onboarding?.Refresh();
            }
        }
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
            client.SetPreviewActive(!_isWindowMoveActive && ReferenceEquals(client, SelectedClient));
        }
    }

    public void SetWindowMoveActive(bool isActive)
    {
        if (_isWindowMoveActive == isActive)
        {
            return;
        }

        _isWindowMoveActive = isActive;
        UpdatePreviewActivity();
        if (!isActive)
        {
            Monitor.RefreshOverview(force: true);
        }
    }

    private async Task SaveAsync()
    {
        await _profileStore.SaveAsync(Profile, CancellationToken.None).ConfigureAwait(true);
        Log.Info("Ayar", $"Profil kaydedildi: {_profileStore.ProfilesDirectory}");
    }

    private async Task ExportProfileAsync()
    {
        var dialog = new SaveFileDialog
        {
            Title = "BabeMacro profilini disa aktar",
            Filter = "BabeMacro Profile (*.json)|*.json|Tum dosyalar (*.*)|*.*",
            FileName = $"{SanitizeFileName(Profile.Name)}.babemacro-profile.json",
            AddExtension = true,
            DefaultExt = ".json"
        };

        if (dialog.ShowDialog(Application.Current?.MainWindow) != true)
        {
            return;
        }

        await using var stream = File.Create(dialog.FileName);
        await JsonSerializer.SerializeAsync(stream, Profile, ProfileJsonOptions, CancellationToken.None).ConfigureAwait(true);
        Log.Info("Profil", $"Profil disa aktarildi: {dialog.FileName}");
    }

    private async Task ImportProfileAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = "BabeMacro profilini ice aktar",
            Filter = "BabeMacro Profile (*.json)|*.json|Tum dosyalar (*.*)|*.*",
            Multiselect = false
        };

        if (dialog.ShowDialog(Application.Current?.MainWindow) != true)
        {
            return;
        }

        try
        {
            await StopAllAsync().ConfigureAwait(true);
            await using var stream = File.OpenRead(dialog.FileName);
            var imported = await JsonSerializer.DeserializeAsync<AppProfile>(stream, ProfileJsonOptions, CancellationToken.None).ConfigureAwait(true);
            if (imported is null)
            {
                MessageBox.Show("Profil dosyasi okunamadi.", "BabeMacro", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var session = await _licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true);
            ApplyImportedProfile(imported, GetEffectiveMaxClients(session));
            await SaveAsync().ConfigureAwait(true);
            Log.Info("Profil", $"Profil ice aktarildi: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            Log.Error("Profil", "Profil ice aktarma basarisiz.", ex);
            MessageBox.Show(ex.Message, "Profil ice aktarma basarisiz", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task ExportClientPresetAsync()
    {
        if (SelectedClient is null)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "BabeMacro client presetini disa aktar",
            Filter = "BabeMacro Client Preset (*.babemacro-preset.json)|*.babemacro-preset.json|JSON (*.json)|*.json|Tum dosyalar (*.*)|*.*",
            FileName = $"{SanitizeFileName(SelectedModule.Id)}-{SanitizeFileName(SelectedClient.Name)}.babemacro-preset.json",
            AddExtension = true,
            DefaultExt = ".json"
        };

        if (dialog.ShowDialog(Application.Current?.MainWindow) != true)
        {
            return;
        }

        var package = ClientPresetPackage.Create(SelectedModule, SelectedClient.Profile);
        await using var stream = File.Create(dialog.FileName);
        await JsonSerializer.SerializeAsync(stream, package, ProfileJsonOptions, CancellationToken.None).ConfigureAwait(true);
        Log.Info("Preset", $"{SelectedClient.Name} preset olarak disa aktarildi: {dialog.FileName}");
    }

    private async Task ImportClientPresetAsync()
    {
        if (SelectedClient is null)
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "BabeMacro client presetini ice aktar",
            Filter = "BabeMacro Client Preset (*.babemacro-preset.json)|*.babemacro-preset.json|JSON (*.json)|*.json|Tum dosyalar (*.*)|*.*",
            Multiselect = false
        };

        if (dialog.ShowDialog(Application.Current?.MainWindow) != true)
        {
            return;
        }

        try
        {
            await using var stream = File.OpenRead(dialog.FileName);
            var package = await JsonSerializer.DeserializeAsync<ClientPresetPackage>(stream, ProfileJsonOptions, CancellationToken.None).ConfigureAwait(true);
            if (package?.Client is null)
            {
                MessageBox.Show("Preset dosyasi okunamadi.", "BabeMacro", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ApplyPresetToClient(package.Client, SelectedClient.Profile);
            SelectedClient.RefreshFromProfile();
            Monitor.RefreshPartyMembers();
            Log.Info("Preset", $"{SelectedClient.Name} preset ayarlari uygulandi: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            Log.Error("Preset", "Preset ice aktarma basarisiz.", ex);
            MessageBox.Show(ex.Message, "Preset ice aktarma basarisiz", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ApplyLibraryPreset()
    {
        ApplyPresetItemToSelected(SelectedPresetLibraryItem);
    }

    private void RebuildPresetLibrary()
    {
        AvailablePresets.Clear();
        var presets = PresetLibraryService.GetPresets(SelectedModule)
            .Concat(PresetMarketplaceService.Load(SelectedModule))
            .Concat(UserPresetLibraryService.Load(SelectedModule))
            .Select(item => new PresetLibraryItemViewModel(item));
        foreach (var preset in presets)
        {
            AvailablePresets.Add(preset);
        }

        SelectedPresetLibraryItem = AvailablePresets.FirstOrDefault();
        PresetLibrary?.RefreshSelection();
    }

    private void SaveSelectedClientAsUserPreset()
    {
        if (SelectedClient is null)
        {
            return;
        }

        var item = UserPresetLibraryService.Save(SelectedModule, SelectedClient.Profile);
        RebuildPresetLibrary();
        SelectedPresetLibraryItem = AvailablePresets.FirstOrDefault(preset => preset.Id == item.Id) ?? AvailablePresets.FirstOrDefault();
        PresetLibrary.SelectedPreset = SelectedPresetLibraryItem;
        Log.Info("Preset", $"{SelectedClient.Name} kisisel preset olarak kaydedildi.");
    }

    private void DeleteUserPreset(PresetLibraryItemViewModel? preset)
    {
        if (preset is null || !preset.IsUserPreset)
        {
            return;
        }

        if (UserPresetLibraryService.Delete(preset.Item))
        {
            Log.Warn("Preset", $"{preset.Name} kisisel preseti silindi.");
        }

        RebuildPresetLibrary();
        PresetLibrary.SelectedPreset = SelectedPresetLibraryItem;
    }

    private void ApplyPresetItemToSelected(PresetLibraryItemViewModel? preset)
    {
        if (SelectedClient is null || preset is null)
        {
            return;
        }

        ApplyPresetToClient(preset.Item.Client, SelectedClient.Profile);
        SelectedClient.GroupName = preset.Item.Client.GroupName;
        SelectedClient.RefreshFromProfile();
        Monitor.RefreshPartyMembers();
        RefreshProfileHealth();
        RefreshQaCenter();
        Log.Info("Preset", $"{preset.Name} hazir preseti {SelectedClient.Name} icin uygulandi.");
    }

    private void ApplyPresetItemToAll(PresetLibraryItemViewModel? preset)
    {
        if (preset is null)
        {
            return;
        }

        foreach (var client in Clients)
        {
            ApplyPresetToClient(preset.Item.Client, client.Profile);
            client.GroupName = preset.Item.Client.GroupName;
            client.RefreshFromProfile();
        }

        Monitor.RefreshPartyMembers();
        RefreshProfileHealth();
        RefreshQaCenter();
        Log.Info("Preset", $"{preset.Name} hazir preseti {Clients.Count} clienta uygulandi.");
    }

    private IEnumerable<OnboardingStepViewModel> BuildOnboardingSteps()
    {
        return
        [
            new("1. Modul preseti", "Secili oyunun varsayilan skill, OCR, HP/MP ve input planini uygula.", () => Profile.GameModule?.ModuleKind ?? "-", RunSetupWizardCommand),
            new("2. Pencere sec", "Secili clienti hedef oyun/emulator penceresine bagla.", () => SelectedClient?.TargetSummary ?? "Client secilmedi.", new RelayCommand(() => ExecuteSelectedClientCommand(client => client.PickHwndCommand), () => SelectedClient is not null)),
            new("3. HP alani", "HP bar alanini sec ve kalibrasyon icin hazirla.", () => SelectedClient?.Hp.Model.Area.IsEmpty == false ? "HP alani secildi" : "HP alani bekliyor", new RelayCommand(() => ExecuteSelectedClientCommand(client => client.PickHpAreaCommand), () => SelectedClient is not null)),
            new("4. MP alani", "MP bar alanini sec ve kalibrasyon icin hazirla.", () => SelectedClient?.Mp.Model.Area.IsEmpty == false ? "MP alani secildi" : "MP alani bekliyor", new RelayCommand(() => ExecuteSelectedClientCommand(client => client.PickMpAreaCommand), () => SelectedClient is not null)),
            new("5. Mob OCR", "Mob ismi veya hedef isim alanini sec, oku ve gerekirse kalibre et.", () => SelectedClient?.AutoAttack.Model.TargetNameArea.IsEmpty == false ? "OCR alani secildi" : "OCR alani bekliyor", new RelayCommand(() => ExecuteSelectedClientCommand(client => client.PickTargetNameAreaCommand), () => SelectedClient is not null)),
            new("6. Performans", "Client sayisina gore akilli performans optimizasyonunu uygula.", () => SmartPerformanceEnabled ? "Akilli performans acik" : "Akilli performans kapali", ApplySmartPerformanceCommand),
            new("7. Kaydet", "Profil dosyasini kaydet ve sonraki acilis icin hazirla.", () => ProfileBackupSummary, SaveCommand)
        ];
    }

    private void ExecuteSelectedClientCommand(Func<ClientViewModel, ICommand> commandFactory)
    {
        if (SelectedClient is null)
        {
            return;
        }

        SelectedTab = SelectedClient;
        var command = commandFactory(SelectedClient);
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }

        RefreshOnboarding();
    }

    private void RefreshOnboarding()
    {
        Onboarding?.Refresh();
        RefreshProfileHealth();
        RefreshQaCenter();
    }

    private void RefreshQaCenter()
    {
        if (QaCenter is null)
        {
            return;
        }

        var report = MacroQaService.Analyze(Profile, SelectedModule);
        var advice = PerformanceAdvisorService.Analyze(Profile.Clients);
        var pack = GameModulePackService.Describe(SelectedModule);
        var moduleSummary = $"{pack.DisplayName}: {pack.PresetNames.Count} preset / {pack.WindowTitleKeywords.Count} pencere anahtari / {pack.RecommendedSetup}";
        var operationsSummary = "Admin v3: satis teslim metni, diagnostics aksiyon plani, kullanici timeline, yenileme ve cihaz reset akislari izlenir. Updater: rollback yedegi ve manifest dogrulama aktif.";
        QaCenter.SetReport(report, advice, moduleSummary, operationsSummary);
    }

    private async Task ExportQaProfilesAsync()
    {
        var directory = Path.Combine(DiagnosticsService.AppDataDirectory, "qa-profiles");
        Directory.CreateDirectory(directory);
        foreach (var profile in MacroQaService.CreateTestProfiles())
        {
            var path = Path.Combine(directory, $"{SanitizeFileName(profile.GameModuleId)}-qa-profile.json");
            await using var stream = File.Create(path);
            await JsonSerializer.SerializeAsync(stream, profile, ProfileJsonOptions, CancellationToken.None).ConfigureAwait(true);
        }

        Log.Warn("QA", $"QA test profilleri yazildi: {directory}");
    }

    private void ExportModuleManifest()
    {
        var directory = Path.Combine(DiagnosticsService.AppDataDirectory, "module-packs");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "module-pack-manifest.txt");
        File.WriteAllText(path, GameModulePackService.BuildManifestText());
        Log.Warn("Modul", $"Modul pack manifesti yazildi: {path}");
    }

    private async Task ApplySelectedProfileTemplateAsync()
    {
        var template = QaCenter.SelectedTemplate?.Item;
        if (template is null)
        {
            return;
        }

        await StopAllAsync().ConfigureAwait(true);
        ApplyImportedProfile(Clone(template.Profile), GetEffectiveMaxClients(await _licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true)));
        await SaveAsync().ConfigureAwait(true);
        RefreshQaCenter();
        Log.Warn("Template", $"{template.Name} profil sablonu uygulandi.");
    }

    private async Task RunSetupWizardAsync()
    {
        if (SelectedClient is null)
        {
            return;
        }

        SelectedClient.IsEnabled = true;
        SelectedClient.GroupName = SelectedClientGroup;
        ApplyModuleDefaultsToSelected();
        SelectedClient.RefreshWindows();
        SelectedTab = SelectedClient;
        SetupWizardSummary = $"{SelectedClient.Name}: modul presetleri uygulandi, pencere listesi yenilendi. Siradaki adimlar: Pencere Sec, HP/MP Alan Sec, OCR Kalibre, Kaydet.";
        Log.Warn("Kurulum", SetupWizardSummary);
        await SaveAsync().ConfigureAwait(true);
    }

    private async Task RunFullSetupWizardAsync()
    {
        foreach (var client in Clients)
        {
            var previousSelection = SelectedClient;
            SelectedClient = client;
            client.IsEnabled = client.Profile.Index == 1 || client.Profile.Target.HasTarget;
            client.GroupName = string.IsNullOrWhiteSpace(client.GroupName)
                ? client.Profile.Index == 1 ? "Farm" : "Support"
                : client.GroupName;
            ApplyModuleDefaultsToSelected();
            client.RefreshWindows();
            SelectedClient = previousSelection ?? Clients.FirstOrDefault();
        }

        SelectedClient ??= Clients.FirstOrDefault();
        if (Profile.ClientTemplate is null && SelectedClient is not null)
        {
            SaveSelectedClientTemplate();
        }

        ApplySmartPerformance(force: true);
        RefreshProfileHealth();
        RefreshQaCenter();
        Monitor.RefreshOverview(force: true);
        SetupWizardSummary = $"{SelectedModule.DisplayName}: tum clientlara modul varsayilanlari, template, akilli performans ve QA hazirligi uygulandi.";
        Log.Warn("Kurulum", SetupWizardSummary);
        await SaveAsync().ConfigureAwait(true);
        RefreshOnboarding();
    }

    private async Task CreateProfileBackupAsync()
    {
        await SaveAsync().ConfigureAwait(true);
        var backupPath = CopyCurrentProfileToBackup();
        ProfileBackupSummary = $"Yedek alindi: {backupPath}";
        RefreshProfileBackups();
        ProfileHistory.SelectedBackup = ProfileBackups.FirstOrDefault(item => string.Equals(item.FilePath, backupPath, StringComparison.OrdinalIgnoreCase));
        ProfileHistory.Summary = ProfileBackupSummary;
        Log.Warn("Profil", ProfileBackupSummary);
    }

    private async Task RestoreLatestProfileBackupAsync()
    {
        var backupPath = GetLatestProfileBackupPath();
        if (string.IsNullOrWhiteSpace(backupPath))
        {
            ProfileBackupSummary = "Geri yuklenecek profil yedegi yok.";
            Log.Warn("Profil", ProfileBackupSummary);
            return;
        }

        await RestoreProfileBackupAsync(backupPath).ConfigureAwait(true);
    }

    private async Task RestoreSelectedProfileBackupAsync()
    {
        var backupPath = ProfileHistory.SelectedBackup?.FilePath;
        if (string.IsNullOrWhiteSpace(backupPath))
        {
            ProfileBackupSummary = "Geri yuklenecek secili profil yedegi yok.";
            ProfileHistory.Summary = ProfileBackupSummary;
            return;
        }

        await RestoreProfileBackupAsync(backupPath).ConfigureAwait(true);
    }

    private void DiffSelectedProfileBackup()
    {
        var backupPath = ProfileHistory.SelectedBackup?.FilePath;
        if (string.IsNullOrWhiteSpace(backupPath) || !File.Exists(backupPath) || !File.Exists(CurrentProfilePath))
        {
            ProfileHistory.DiffSummary = "Diff icin aktif profil ve secili yedek bulunamadi.";
            return;
        }

        var currentLines = File.ReadAllLines(CurrentProfilePath).Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
        var backupLines = File.ReadAllLines(backupPath).Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
        var currentSet = currentLines.ToHashSet(StringComparer.Ordinal);
        var backupSet = backupLines.ToHashSet(StringComparer.Ordinal);
        var added = currentSet.Except(backupSet, StringComparer.Ordinal).Count();
        var removed = backupSet.Except(currentSet, StringComparer.Ordinal).Count();
        ProfileHistory.DiffSummary = $"Aktif profil farki: +{added} / -{removed} satir. Aktif {currentLines.Count}, yedek {backupLines.Count} satir.";
        ProfileHistory.Summary = ProfileHistory.DiffSummary;
    }

    private async Task RestoreProfileBackupAsync(string backupPath)
    {
        try
        {
            await StopAllAsync().ConfigureAwait(true);
            await using var stream = File.OpenRead(backupPath);
            var imported = await JsonSerializer.DeserializeAsync<AppProfile>(stream, ProfileJsonOptions, CancellationToken.None).ConfigureAwait(true);
            if (imported is null)
            {
                ProfileBackupSummary = "Profil yedegi okunamadi.";
                return;
            }

            var session = await _licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true);
            ApplyImportedProfile(imported, GetEffectiveMaxClients(session));
            await SaveAsync().ConfigureAwait(true);
            ProfileBackupSummary = $"Yedek geri yuklendi: {backupPath}";
            RefreshProfileBackups();
            ProfileHistory.Summary = ProfileBackupSummary;
            Log.Warn("Profil", ProfileBackupSummary);
        }
        catch (Exception ex)
        {
            ProfileBackupSummary = $"Yedek geri yuklenemedi: {ex.Message}";
            ProfileHistory.Summary = ProfileBackupSummary;
            Log.Error("Profil", ProfileBackupSummary, ex);
        }
    }

    private async Task StartSelectedGroupAsync()
    {
        var gate = await _licenseGate.EnsureCanRunAsync("Macro.Start", CancellationToken.None).ConfigureAwait(true);
        if (!gate.Allowed)
        {
            Log.Error("Lisans", gate.Reason, new InvalidOperationException(gate.Reason));
            return;
        }

        var started = 0;
        foreach (var client in Clients.Where(IsInSelectedGroup).Where(client => client.IsEnabled && client.Profile.Target.HasTarget))
        {
            if (!client.IsRunning)
            {
                await client.StartAsync().ConfigureAwait(true);
                started++;
            }
        }

        Log.Info("Grup", started == 0 ? $"{SelectedClientGroup} icin baslatilacak client yok." : $"{SelectedClientGroup}: {started} client baslatildi.");
        ApplySmartPerformance(force: false);
        Monitor.RefreshOverview();
    }

    private async Task StopSelectedGroupAsync()
    {
        var stopped = 0;
        foreach (var client in Clients.Where(IsInSelectedGroup))
        {
            if (client.IsRunning)
            {
                stopped++;
            }

            await client.StopAsync().ConfigureAwait(true);
        }

        Log.Warn("Grup", $"{SelectedClientGroup}: {stopped} client durduruldu.");
        Monitor.RefreshOverview();
    }

    private void SetSelectedGroupEnabled(bool isEnabled)
    {
        foreach (var client in Clients.Where(IsInSelectedGroup))
        {
            client.IsEnabled = isEnabled;
        }

        Log.Warn("Grup", $"{SelectedClientGroup}: clientlar {(isEnabled ? "aktif" : "pasif")} yapildi.");
        Monitor.RefreshOverview();
    }

    private Task<string> ExportDiagnosticsAsync()
    {
        return DiagnosticsService.ExportAsync(Profile, _profileStore, Log, CancellationToken.None);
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
        profile.GroupName = SelectedClientGroup;
        var client = CreateClientViewModel(profile);
        AttachClientTab(client);
        UpdatePreviewActivity();
        await RefreshClientEntitlementAsync().ConfigureAwait(true);
        ApplySmartPerformance(force: false);
        RefreshProfileHealth();
        Log.Info("Client", $"{client.Name} eklendi.");
    }

    private async Task DuplicateClientAsync(object? parameter)
    {
        if (parameter is not ClientViewModel source)
        {
            return;
        }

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

        var nextIndex = GetNextClientIndex();
        var profile = Clone(source.Profile);
        PrepareNewClientProfile(profile, nextIndex, source.GroupName);
        EnsureClientDefaults(profile);

        Profile.Clients.Add(profile);
        var client = CreateClientViewModel(profile);
        AttachClientTab(client);
        UpdatePreviewActivity();
        await RefreshClientEntitlementAsync().ConfigureAwait(true);
        ApplySmartPerformance(force: false);
        RefreshProfileHealth();
        Log.Info("Client", $"{source.Name} ayarlari {client.Name} olarak kopyalandi.");
    }

    private async Task RemoveClientAsync(object? parameter)
    {
        if (parameter is not ClientViewModel client || Clients.Count <= 1)
        {
            return;
        }

        await client.StopAsync().ConfigureAwait(true);
        client.SetPreviewActive(false);
        Clients.Remove(client);
        Profile.Clients.Remove(client.Profile);
        Monitor.RemoveClient(client);
        Tabs.Remove(client);

        SelectedClient = Clients.FirstOrDefault();
        SelectedTab = (object?)SelectedClient ?? Monitor;
        UpdatePreviewActivity();
        RaiseClientCommandStates();
        await RefreshClientEntitlementAsync().ConfigureAwait(true);
        ApplySmartPerformance(force: false);
        RefreshProfileHealth();
        Log.Info("Client", $"{client.Name} silindi.");
    }

    private void MoveClientUp(object? parameter)
    {
        if (parameter is not ClientViewModel client)
        {
            return;
        }

        MoveClient(client, -1);
    }

    private void MoveClientDown(object? parameter)
    {
        if (parameter is not ClientViewModel client)
        {
            return;
        }

        MoveClient(client, 1);
    }

    private void MoveClient(ClientViewModel client, int direction)
    {
        var oldIndex = Clients.IndexOf(client);
        var newIndex = oldIndex + direction;
        if (oldIndex < 0 || newIndex < 0 || newIndex >= Clients.Count)
        {
            return;
        }

        Clients.Move(oldIndex, newIndex);
        ReindexVisibleClients();
        Monitor.ReplaceClients(Clients);
        RebuildTabsPreservingSelection();
        RaiseClientCommandStates();
        SelectedClient = client;
        SelectedTab = client;
        Log.Info("Client", $"{client.Name} sirasi guncellendi.");
    }

    private void AttachClientTab(ClientViewModel client)
    {
        Clients.Add(client);
        ReindexVisibleClients();
        Monitor.AddClient(client);
        Tabs.Insert(Math.Max(0, Clients.Count - 1), client);
        SelectedClient = client;
        SelectedTab = client;
        RaiseClientCommandStates();
    }

    private void ReindexVisibleClients()
    {
        for (var index = 0; index < Clients.Count; index++)
        {
            var client = Clients[index];
            client.Profile.Index = index + 1;
            client.NotifyProfileOrderChanged();
        }

        Profile.Clients = Profile.Clients
            .OrderBy(client => Clients.FirstOrDefault(visible => ReferenceEquals(visible.Profile, client)) is { } visible
                ? Clients.IndexOf(visible)
                : int.MaxValue)
            .ThenBy(client => client.Index)
            .ToList();
    }

    private void RebuildTabsPreservingSelection()
    {
        Tabs.Clear();
        foreach (var client in Clients)
        {
            Tabs.Add(client);
        }

        Tabs.Add(Onboarding);
        Tabs.Add(QaCenter);
        Tabs.Add(PresetLibrary);
        Tabs.Add(ProfileHistory);
        Tabs.Add(Monitor);
        Tabs.Add(Account);
    }

    private ClientProfile GetOrCreateNextClientProfile()
    {
        var ordered = Profile.Clients.OrderBy(client => client.Index).ToList();
        if (Clients.Count < ordered.Count)
        {
            return ordered[Clients.Count];
        }

        var nextIndex = GetNextClientIndex();
        var profile = Profile.ClientTemplate is null
            ? ClientProfile.CreateDefault(nextIndex)
            : Clone(Profile.ClientTemplate);
        PrepareNewClientProfile(profile, nextIndex, SelectedClientGroup);
        Profile.Clients.Add(profile);
        return profile;
    }

    private static void PrepareNewClientProfile(ClientProfile profile, int index, string groupName)
    {
        profile.Index = index;
        profile.Name = $"Client {index}";
        profile.GroupName = string.IsNullOrWhiteSpace(groupName) ? "Farm" : groupName;
        profile.IsEnabled = false;
        profile.Target = new WindowTargetSnapshot();
        profile.PartyHeal ??= new PartyHealSettings();
        profile.PartyBuff ??= new PartyBuffSettings();
        profile.PartyHeal.Target = profile.Target;
        profile.PartyBuff.Target = profile.Target;
        profile.Stats = new ClientRuntimeStats();
    }

    private int GetNextClientIndex()
    {
        return Profile.Clients.Count == 0 ? 1 : Profile.Clients.Max(client => client.Index) + 1;
    }

    private ClientViewModel CreateClientViewModel(ClientProfile client)
    {
        return new ClientViewModel(client, _targeting, _capture, _ocr, _inputRouter, _inputSender, _inputQueue, _selection, _hwndPicker, Log, _licenseGate, () => Profile.UiPerformanceMode);
    }

    private async Task RefreshClientEntitlementAsync()
    {
        var session = await _licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true);
        var maxClients = GetEffectiveMaxClients(session);
        await EnforceVisibleClientLimitAsync(maxClients).ConfigureAwait(true);
        ClientEntitlementText = maxClients == int.MaxValue
            ? "Client hakki: sinirsiz"
            : $"Client hakki: {Clients.Count}/{maxClients}";
        RaiseClientCommandStates();
    }

    private async Task EnforceVisibleClientLimitAsync(int maxClients)
    {
        if (maxClients == int.MaxValue || Clients.Count <= maxClients)
        {
            return;
        }

        var overflow = Clients.Skip(maxClients).ToList();
        foreach (var client in overflow)
        {
            await client.StopAsync().ConfigureAwait(true);
            client.IsEnabled = false;
            client.SetPreviewActive(false);
            Clients.Remove(client);
            Monitor.RemoveClient(client);
            Tabs.Remove(client);
        }

        SelectedClient = Clients.FirstOrDefault();
        SelectedTab = (object?)SelectedClient ?? Monitor;
        UpdatePreviewActivity();
        Log.Warn("Lisans", $"{overflow.Count} client lisans limiti nedeniyle pasife alindi. 30 gunluk paket aktif olunca tekrar eklenebilir.");
    }

    private static int GetEffectiveMaxClients(ClientLicenseSession? session)
    {
        return session?.EffectiveMaxClients(DateTimeOffset.UtcNow) ?? 3;
    }

    private int ResolveInitialMaxClients()
    {
        try
        {
            var session = _licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None)
                .ConfigureAwait(false)
                .GetAwaiter()
                .GetResult();
            return GetEffectiveMaxClients(session);
        }
        catch (Exception ex)
        {
            Log.Warn("Lisans", $"Client limiti okunamadi, varsayilan 3 client kullaniliyor: {ex.Message}");
            return 3;
        }
    }

    private void RaiseClientCommandStates()
    {
        (DuplicateClientCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (RemoveClientCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (MoveClientUpCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (MoveClientDownCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ApplyModuleDefaultsToAllCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ApplyLibraryPresetCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (RunSetupWizardCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (SaveClientTemplateCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ApplyClientTemplateCommand as RelayCommand)?.RaiseCanExecuteChanged();
        RaiseGroupCommandStates();
    }

    private async Task StopAllAsync()
    {
        foreach (var client in Clients)
        {
            await client.StopAsync().ConfigureAwait(true);
        }
    }

    private async Task EmergencyStopAsync()
    {
        await StopAllAsync().ConfigureAwait(true);
        Log.Warn("Acil", "Tum clientlar ve parti modulleri durduruldu.");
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
        ApplySmartPerformance(force: false);
    }

    private void LicenseGateOnInvalidated(object? sender, LicenseGateInvalidatedEventArgs e)
    {
        Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            Log.Error("Lisans", $"Lisans dogrulanamadi: {e.Reason}", new InvalidOperationException(e.Reason));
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
            CopySettings(source.Profile, target.Profile, dialog.Options);
            target.RefreshFromProfile();
        }

        Monitor.RefreshPartyMembers();
        Log.Info("Kopya", $"{source.Name} ayarlari {targets.Count} aktif clienta kopyalandi");
    }

    private void SaveSelectedClientTemplate()
    {
        if (SelectedClient is null)
        {
            return;
        }

        var template = Clone(SelectedClient.Profile);
        PrepareNewClientProfile(template, 1, SelectedClient.GroupName);
        template.Name = $"{SelectedClient.Name} Template";
        Profile.ClientTemplate = template;
        OnPropertyChanged(nameof(ClientTemplateSummary));
        (ApplyClientTemplateCommand as RelayCommand)?.RaiseCanExecuteChanged();
        Log.Info("Template", $"{SelectedClient.Name} yeni client template olarak kaydedildi.");
    }

    private void ApplyClientTemplateToSelected()
    {
        if (SelectedClient is null || Profile.ClientTemplate is null)
        {
            return;
        }

        var currentName = SelectedClient.Name;
        var currentIndex = SelectedClient.Profile.Index;
        var currentGroup = SelectedClient.GroupName;
        ApplyPresetToClient(Profile.ClientTemplate, SelectedClient.Profile);
        SelectedClient.Profile.Index = currentIndex;
        SelectedClient.Name = currentName;
        SelectedClient.GroupName = currentGroup;
        SelectedClient.RefreshFromProfile();
        Monitor.RefreshPartyMembers();
        Log.Info("Template", $"{currentName} icin kayitli client template uygulandi.");
    }

    private void ApplyPerformancePresetToSelected()
    {
        if (SelectedClient is null)
        {
            return;
        }

        ApplyPerformancePreset(SelectedClient, SelectedClientPerformancePreset);
        SelectedClient.RefreshFromProfile();
        RefreshProfileHealth();
        Monitor.RefreshOverview(force: true);
        Log.Info("Performans", $"{SelectedClient.Name} icin {SelectedClientPerformancePreset} preseti uygulandi.");
    }

    private void ApplyPerformancePresetToAll()
    {
        foreach (var client in Clients)
        {
            ApplyPerformancePreset(client, SelectedClientPerformancePreset);
            client.RefreshFromProfile();
        }

        RefreshProfileHealth();
        Monitor.RefreshOverview(force: true);
        Log.Info("Performans", $"{Clients.Count} client icin {SelectedClientPerformancePreset} preseti uygulandi.");
    }

    private void ApplyPerformancePreset(ClientViewModel client, ClientPerformancePreset preset)
    {
        switch (preset)
        {
            case ClientPerformancePreset.CokluClient:
                SelectedUiPerformanceMode = UiPerformanceMode.Akici;
                client.Profile.PerformanceMode = ClientPerformanceMode.DusukYuk;
                client.AutoAttack.Model.OcrIntervalMs = Math.Max(client.AutoAttack.Model.OcrIntervalMs, 1800);
                client.AutoAttack.Model.AttackTickMs = Math.Max(client.AutoAttack.Model.AttackTickMs, 160);
                client.CaptchaGuard.Model.ScanIntervalMs = Math.Max(client.CaptchaGuard.Model.ScanIntervalMs, 2200);
                break;
            case ClientPerformancePreset.HizliTepki:
                SelectedUiPerformanceMode = UiPerformanceMode.Dengeli;
                client.Profile.PerformanceMode = ClientPerformanceMode.HizliTepki;
                client.AutoAttack.Model.OcrIntervalMs = Math.Clamp(client.AutoAttack.Model.OcrIntervalMs, 250, 900);
                client.AutoAttack.Model.AttackTickMs = Math.Clamp(client.AutoAttack.Model.AttackTickMs, 60, 120);
                client.CaptchaGuard.Model.ScanIntervalMs = Math.Clamp(client.CaptchaGuard.Model.ScanIntervalMs, 700, 1400);
                break;
            case ClientPerformancePreset.DetayliTest:
                SelectedUiPerformanceMode = UiPerformanceMode.DetayliIzleme;
                client.Profile.PerformanceMode = ClientPerformanceMode.HizliTepki;
                client.AutoAttack.Model.OcrIntervalMs = 300;
                client.AutoAttack.Model.AttackTickMs = 80;
                client.CaptchaGuard.Model.ScanIntervalMs = 700;
                break;
            default:
                SelectedUiPerformanceMode = UiPerformanceMode.Dengeli;
                client.Profile.PerformanceMode = ClientPerformanceMode.Dengeli;
                client.AutoAttack.Model.OcrIntervalMs = Math.Clamp(client.AutoAttack.Model.OcrIntervalMs, 700, 1400);
                client.AutoAttack.Model.AttackTickMs = Math.Clamp(client.AutoAttack.Model.AttackTickMs, 100, 180);
                client.CaptchaGuard.Model.ScanIntervalMs = Math.Clamp(client.CaptchaGuard.Model.ScanIntervalMs, 1200, 1800);
                break;
        }

        client.RefreshUiPerformanceMode();
    }

    private void ApplySmartPerformance(bool force)
    {
        if (!SmartPerformanceEnabled && !force)
        {
            return;
        }

        var enabledCount = Clients.Count(client => client.IsEnabled);
        var runningCount = Clients.Count(client => client.IsRunning);
        var loops = Clients
            .Select(client => client.Profile.Stats.LastLoopMs)
            .Where(loop => loop > 0)
            .ToList();
        var averageLoop = loops.Count == 0 ? 0 : loops.Average();
        var heavy = Clients.Count >= 4 || enabledCount >= 4 || runningCount >= 4 || averageLoop >= 110;
        var targetPreset = heavy ? ClientPerformancePreset.CokluClient : RuntimePlan.PerformancePreset;
        var signature = $"{targetPreset}:{Clients.Count}:{enabledCount}:{runningCount}:{averageLoop:F0}";

        if (!force && !heavy)
        {
            SelectedClientPerformancePreset = targetPreset;
            _lastSmartPerformanceSignature = signature;
            Monitor.RefreshOverview(force: true);
            return;
        }

        if (!force && string.Equals(signature, _lastSmartPerformanceSignature, StringComparison.Ordinal))
        {
            return;
        }

        _lastSmartPerformanceSignature = signature;
        SelectedClientPerformancePreset = targetPreset;
        foreach (var client in Clients)
        {
            ApplyPerformancePreset(client, targetPreset);
            client.RefreshFromProfile();
        }

        Monitor.RefreshOverview(force: true);
        RefreshProfileHealth();
        Log.Info("Performans", heavy
            ? $"Akilli performans coklu client modunu uyguladi. Ortalama loop: {(averageLoop <= 0 ? "-" : $"{averageLoop:F0} ms")}."
            : $"Akilli performans {RuntimePlan.ModuleName} runtime planini uyguladi.");
    }

    private void EditGameModule()
    {
        Profile.GameModule ??= new GameModuleProfileSettings();
        var dialog = new GameModuleEditorWindow(Profile.GameModule, SelectedModule)
        {
            Owner = Application.Current?.MainWindow
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        if (Enum.TryParse<InputDispatchMode>(Profile.GameModule.RecommendedInputMode, out var inputMode))
        {
            SelectedInputMode = inputMode;
        }

        OnPropertyChanged(nameof(ModuleNotes));
        OnPropertyChanged(nameof(ModuleSummary));
        Log.Info("Modul", $"{SelectedModule.DisplayName} modul ayarlari guncellendi.");
    }

    private void ApplyModuleDefaultsToSelected()
    {
        if (SelectedClient is null)
        {
            return;
        }

        GameModuleProfileDefaults.ApplyClientDefaults(SelectedClient.Profile, SelectedModule);
        SelectedClient.RefreshFromProfile();
        Monitor.RefreshPartyMembers();
        Log.Info("Modul", $"{SelectedModule.DisplayName} varsayilanlari {SelectedClient.Name} icin uygulandi.");
    }

    private void ApplyModuleDefaultsToAll()
    {
        foreach (var client in Clients)
        {
            GameModuleProfileDefaults.ApplyClientDefaults(client.Profile, SelectedModule);
            client.RefreshFromProfile();
        }

        Monitor.RefreshPartyMembers();
        Log.Info("Modul", $"{SelectedModule.DisplayName} varsayilanlari {Clients.Count} clienta uygulandi.");
    }

    private static void CopySettings(ClientProfile source, ClientProfile target, CopyClientSettingsOptions options)
    {
        if (options.CopyPerformance)
        {
            target.PerformanceMode = source.PerformanceMode;
        }

        if (options.CopyBars)
        {
            ApplyClone(source.Hp, target.Hp);
            ApplyClone(source.Mp, target.Mp);
        }

        if (options.CopyMacros)
        {
            target.MacroSlots = Clone(source.MacroSlots);
        }

        if (options.CopyClicks)
        {
            target.ClickSlots = Clone(source.ClickSlots);
        }

        if (options.CopyAutoAttack)
        {
            ApplyClone(source.AutoAttack, target.AutoAttack);
        }

        if (options.CopyParty)
        {
            ApplyClone(source.PartyHeal, target.PartyHeal);
            ApplyClone(source.PartyBuff, target.PartyBuff);
        }

        if (options.CopyGuard)
        {
            ApplyClone(source.CaptchaGuard, target.CaptchaGuard);
        }

        if (options.CopyAlerts)
        {
            ApplyClone(source.Alerts, target.Alerts);
        }

        target.PartyHeal.Target = target.Target;
        target.PartyBuff.Target = target.Target;
    }

    private static void ApplyPresetToClient(ClientProfile source, ClientProfile target)
    {
        target.PerformanceMode = source.PerformanceMode;
        ApplyClone(source.Hp, target.Hp);
        ApplyClone(source.Mp, target.Mp);
        target.MacroSlots = Clone(source.MacroSlots);
        target.ClickSlots = Clone(source.ClickSlots);
        ApplyClone(source.AutoAttack, target.AutoAttack);
        ApplyClone(source.PartyHeal, target.PartyHeal);
        ApplyClone(source.PartyBuff, target.PartyBuff);
        ApplyClone(source.CaptchaGuard, target.CaptchaGuard);
        ApplyClone(source.Alerts, target.Alerts);
        target.PartyHeal.Target = target.Target;
        target.PartyBuff.Target = target.Target;
    }

    private void ApplyImportedProfile(AppProfile imported, int maxClients)
    {
        imported.Name = string.IsNullOrWhiteSpace(imported.Name) ? "Imported" : imported.Name;
        imported.Clients ??= [];
        while (imported.Clients.Count < 3)
        {
            imported.Clients.Add(ClientProfile.CreateDefault(imported.Clients.Count + 1));
        }

        foreach (var client in imported.Clients)
        {
            EnsureClientDefaults(client);
        }

        Profile.Name = imported.Name;
        Profile.DebugEnabled = imported.DebugEnabled;
        Profile.UiPerformanceMode = imported.UiPerformanceMode;
        Profile.ClientTemplate = imported.ClientTemplate;
        Profile.ClientGroups = imported.ClientGroups?.Count > 0 ? imported.ClientGroups : Profile.ClientGroups;
        Profile.Clients = imported.Clients.OrderBy(client => client.Index).ToList();
        Profile.PartyHeal = imported.PartyHeal ?? new();
        Profile.PartyBuff = imported.PartyBuff ?? new();
        GameModuleProfileDefaults.Apply(Profile, SelectedModule, forceClientDefaults: false);
        Log.DebugEnabled = Profile.DebugEnabled;
        OnPropertyChanged(nameof(ProfileName));
        OnPropertyChanged(nameof(DebugEnabled));
        OnPropertyChanged(nameof(SelectedUiPerformanceMode));
        OnPropertyChanged(nameof(ClientTemplateSummary));
        ClientGroupNames.Clear();
        foreach (var groupName in Profile.ClientGroups.Select(group => group.Name).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            ClientGroupNames.Add(groupName);
        }

        SelectedClientGroup = ClientGroupNames.FirstOrDefault() ?? "Farm";

        Clients.Clear();
        foreach (var clientProfile in Profile.Clients.Take(Math.Min(Profile.Clients.Count, maxClients)))
        {
            Clients.Add(CreateClientViewModel(clientProfile));
        }

        SelectedClient = Clients.FirstOrDefault();
        Monitor.ReplaceClients(Clients);
        Tabs.Clear();
        foreach (var client in Clients)
        {
            Tabs.Add(client);
        }

        Tabs.Add(Onboarding);
        Tabs.Add(QaCenter);
        Tabs.Add(PresetLibrary);
        Tabs.Add(ProfileHistory);
        Tabs.Add(Monitor);
        Tabs.Add(Account);
        SelectedTab = SelectedClient;
        UpdatePreviewActivity();
        RefreshProfileBackups();
        foreach (var client in Clients)
        {
            client.RefreshUiPerformanceMode();
        }

        RebuildPresetLibrary();
        RefreshProfileHealth();
        RefreshQaCenter();
    }

    private static void EnsureClientDefaults(ClientProfile client)
    {
        client.Name = string.IsNullOrWhiteSpace(client.Name) ? $"Client {Math.Max(1, client.Index)}" : client.Name;
        client.Index = client.Index <= 0 ? 1 : client.Index;
        client.GroupName = string.IsNullOrWhiteSpace(client.GroupName) ? "Farm" : client.GroupName;
        client.Target ??= new WindowTargetSnapshot();
        client.Hp ??= BarWatcherSettings.CreateHpDefault();
        client.Mp ??= BarWatcherSettings.CreateMpDefault();
        client.AutoAttack ??= new AutoAttackSettings();
        client.PartyHeal ??= new PartyHealSettings();
        client.PartyBuff ??= new PartyBuffSettings();
        client.CaptchaGuard ??= CaptchaGuardSettings.CreateDefault();
        client.Alerts ??= ClientAlertSettings.CreateDefault();
        client.MacroSlots ??= Enumerable.Range(1, 8).Select(MacroSlotSettings.CreateDefault).ToList();
        client.ClickSlots ??=
        [
            new ClickSlotSettings { Name = "Y", PeriodMs = 1000 },
            new ClickSlotSettings { Name = "Extra1", PeriodMs = 1500 },
            new ClickSlotSettings { Name = "Extra2", PeriodMs = 2000 },
            new ClickSlotSettings { Name = "Extra3", PeriodMs = 2500 }
        ];
        client.PartyHeal.Target = client.Target;
        client.PartyBuff.Target = client.Target;
    }

    private void EnsureProfileGroups()
    {
        Profile.ClientGroups ??= [];
        foreach (var name in new[] { "Farm", "Support", "Test" })
        {
            if (Profile.ClientGroups.All(group => !string.Equals(group.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                Profile.ClientGroups.Add(new ClientGroupSettings { Name = name });
            }
        }

        foreach (var client in Profile.Clients)
        {
            if (string.IsNullOrWhiteSpace(client.GroupName))
            {
                client.GroupName = client.Index == 2 ? "Support" : client.Index == 3 ? "Test" : "Farm";
            }
        }
    }

    private bool IsInSelectedGroup(ClientViewModel client)
    {
        return string.Equals(client.GroupName, SelectedClientGroup, StringComparison.OrdinalIgnoreCase);
    }

    private void RaiseGroupCommandStates()
    {
        (StartSelectedGroupCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (StopSelectedGroupCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (EnableSelectedGroupCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (DisableSelectedGroupCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    private string CopyCurrentProfileToBackup()
    {
        Directory.CreateDirectory(ProfileBackupDirectory);
        var currentPath = CurrentProfilePath;
        if (!File.Exists(currentPath))
        {
            throw new FileNotFoundException("Aktif profil dosyasi bulunamadi.", currentPath);
        }

        var backupPath = Path.Combine(ProfileBackupDirectory, $"{SanitizeFileName(Profile.Name)}-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.json");
        File.Copy(currentPath, backupPath, overwrite: true);
        return backupPath;
    }

    private void RefreshProfileBackups()
    {
        Directory.CreateDirectory(ProfileBackupDirectory);
        var selectedPath = ProfileHistory?.SelectedBackup?.FilePath;
        ProfileBackups.Clear();
        foreach (var path in Directory.EnumerateFiles(ProfileBackupDirectory, $"{SanitizeFileName(Profile.Name)}-*.json", SearchOption.TopDirectoryOnly)
                     .OrderByDescending(File.GetLastWriteTimeUtc))
        {
            ProfileBackups.Add(new ProfileBackupItemViewModel(path));
        }

        if (ProfileHistory is null)
        {
            return;
        }

        ProfileHistory.Summary = ProfileBackups.Count == 0
            ? "Profil yedegi yok."
            : $"{ProfileBackups.Count} profil yedegi listelendi.";
        ProfileHistory.SelectedBackup = ProfileBackups.FirstOrDefault(item => string.Equals(item.FilePath, selectedPath, StringComparison.OrdinalIgnoreCase))
            ?? ProfileBackups.FirstOrDefault();
        (RestoreSelectedProfileBackupCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }

    private void RefreshProfileHealth()
    {
        ProfileHealthItems.Clear();

        if (Profile.UiPerformanceMode == UiPerformanceMode.DetayliIzleme && Clients.Count > 3)
        {
            AddHealth("Warning", "UI", "Detayli Izleme modu cok clientta pencere tasima ve scroll yukunu artirabilir.", "Coklu clientta Akici veya Dengeli UI modunu kullan.", () =>
            {
                SelectedUiPerformanceMode = UiPerformanceMode.Akici;
                RefreshProfileHealth();
            });
        }

        if (Profile.ClientTemplate is null)
        {
            AddHealth("Info", "Template", "Yeni clientlar icin kayitli template yok.", "Stabil ayarli bir clienti secip Template Yap komutunu kullan.", () =>
            {
                if (SelectedClient is not null)
                {
                    SaveSelectedClientTemplate();
                    RefreshProfileHealth();
                }
            });
        }

        foreach (var client in Clients)
        {
            if (!client.Profile.Target.HasTarget)
            {
                AddHealth("Warning", client.Name, "Hedef pencere bagli degil.", "Client sekmesinde Pencere Sec komutunu kullan.", () => ExecuteClientFix(client, client.PickHwndCommand));
            }

            if (client.IsEnabled && !client.Profile.Target.HasTarget)
            {
                AddHealth("Error", client.Name, "Aktif client hedef olmadan baslatilamaz.", "Hedef pencereyi bagla veya clienti pasife al.", () =>
                {
                    SelectClientForFix(client);
                    client.IsEnabled = false;
                    RefreshProfileHealth();
                });
            }

            if (client.Hp.IsEnabled && client.Hp.Model.Area.IsEmpty)
            {
                AddHealth("Warning", client.Name, "HP izleyici aktif ama HP alani bos.", "HP Alan Sec ve Kalibre komutlarini calistir.", () => ExecuteClientFix(client, client.PickHpAreaCommand));
            }

            if (client.Mp.IsEnabled && client.Mp.Model.Area.IsEmpty)
            {
                AddHealth("Warning", client.Name, "MP izleyici aktif ama MP alani bos.", "MP Alan Sec ve Kalibre komutlarini calistir.", () => ExecuteClientFix(client, client.PickMpAreaCommand));
            }

            if (client.AutoAttack.IsOcrEnabled && client.AutoAttack.Model.TargetNameArea.IsEmpty)
            {
                AddHealth("Info", client.Name, "Mob OCR aktif ama hedef isim alani bos.", "Mob sekmesinden Alan sec ve Oku ile test et.", () => ExecuteClientFix(client, client.PickTargetNameAreaCommand));
            }

            if (client.CaptchaGuard.IsEnabled && client.CaptchaGuard.Model.Area.IsEmpty)
            {
                AddHealth("Info", client.Name, "Mekanik Guard aktif ama izleme alani bos.", "Other/Mekanik Guard alanini sec veya guard'i kapat.", () => ExecuteClientFix(client, client.PickCaptchaAreaCommand));
            }
        }

        if (ProfileHealthItems.Count == 0)
        {
            AddHealth("Ok", "Profil", "Saglik kontrolunde sorun gorunmuyor.", "Kaydet ve yedek al.");
        }

        (DisableTargetlessClientsCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    private void AutoFixProfileHealth()
    {
        var fixedCount = 0;

        if (Profile.UiPerformanceMode == UiPerformanceMode.DetayliIzleme && Clients.Count > 3)
        {
            SelectedUiPerformanceMode = UiPerformanceMode.Akici;
            fixedCount++;
        }

        if (Profile.ClientTemplate is null && SelectedClient is not null)
        {
            SaveSelectedClientTemplate();
            fixedCount++;
        }

        foreach (var client in Clients.Where(client => client.IsEnabled && !client.Profile.Target.HasTarget))
        {
            client.IsEnabled = false;
            fixedCount++;
        }

        RefreshProfileHealth();
        Monitor.RefreshOverview(force: true);

        if (fixedCount == 0)
        {
            Log.Info("Profil", "Otomatik uygulanacak profil sagligi duzeltmesi yok.");
            return;
        }

        Log.Info("Profil", $"{fixedCount} guvenli profil sagligi duzeltmesi uygulandi.");
    }

    private void DisableTargetlessClients()
    {
        var disabled = 0;
        foreach (var client in Clients.Where(client => client.IsEnabled && !client.Profile.Target.HasTarget).ToList())
        {
            client.IsEnabled = false;
            disabled++;
        }

        RefreshProfileHealth();
        RefreshQaCenter();
        Monitor.RefreshOverview(force: true);

        if (disabled == 0)
        {
            Log.Info("QA", "Hedefsiz aktif client bulunmadi.");
            return;
        }

        Log.Warn("QA", $"{disabled} hedefsiz aktif client pasife alindi.");
    }

    private void AddHealth(string severity, string scope, string message, string action)
    {
        ProfileHealthItems.Add(new ProfileHealthItemViewModel(severity, scope, message, action));
    }

    private void AddHealth(string severity, string scope, string message, string action, Action fix)
    {
        ProfileHealthItems.Add(new ProfileHealthItemViewModel(severity, scope, message, action, new RelayCommand(fix)));
    }

    private void ExecuteClientFix(ClientViewModel client, ICommand command)
    {
        SelectClientForFix(client);
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }

    private void SelectClientForFix(ClientViewModel client)
    {
        SelectedClient = client;
        SelectedTab = client;
    }

    private void OpenProfileBackupFolder()
    {
        Directory.CreateDirectory(ProfileBackupDirectory);
        Process.Start(new ProcessStartInfo(ProfileBackupDirectory)
        {
            UseShellExecute = true
        });
    }

    private string? GetLatestProfileBackupPath()
    {
        if (!Directory.Exists(ProfileBackupDirectory))
        {
            return null;
        }

        return Directory.EnumerateFiles(ProfileBackupDirectory, $"{SanitizeFileName(Profile.Name)}-*.json", SearchOption.TopDirectoryOnly)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
    }

    private string CurrentProfilePath => Path.Combine(_profileStore.ProfilesDirectory, $"{SanitizeFileName(Profile.Name)}.json");

    private string ProfileBackupDirectory => Path.Combine(_profileStore.ProfilesDirectory, "backups");

    private static string SanitizeFileName(string value)
    {
        var safe = string.Join("_", value.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(safe) ? "BabeMacro" : safe;
    }

    private static T Clone<T>(T value)
    {
        var json = JsonSerializer.Serialize(value, ProfileJsonOptions);
        return JsonSerializer.Deserialize<T>(json, ProfileJsonOptions)!;
    }

    private static void ApplyClone<T>(T source, T target)
    {
        var clone = Clone(source);
        foreach (var property in typeof(T).GetProperties().Where(p => p.CanRead && p.CanWrite))
        {
            property.SetValue(target, property.GetValue(clone));
        }
    }

    public sealed class ClientPresetPackage
    {
        public string Format { get; set; } = "BabeMacro.ClientPreset";
        public string FormatVersion { get; set; } = "1.0";
        public string AppVersion { get; set; } = "1.10.0";
        public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
        public string ModuleId { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;
        public string PresetName { get; set; } = string.Empty;
        public ClientProfile Client { get; set; } = ClientProfile.CreateDefault(1);

        public static ClientPresetPackage Create(GameModuleDefinition module, ClientProfile source)
        {
            var client = MainViewModel.Clone(source);
            client.Index = 1;
            client.Target = new WindowTargetSnapshot();
            client.PartyHeal.Target = client.Target;
            client.PartyBuff.Target = client.Target;
            client.Stats = new ClientRuntimeStats();
            return new ClientPresetPackage
            {
                ModuleId = module.Id,
                ModuleName = module.DisplayName,
                PresetName = source.Name,
                Client = client
            };
        }
    }
}

public sealed class MonitorTabViewModel : ObservableObject
{
    private DateTimeOffset _lastOverviewRefreshAt = DateTimeOffset.MinValue;
    private DateTimeOffset _lastPerformanceSampleAt = DateTimeOffset.MinValue;
    private MonitorClientFilter _selectedFilter = MonitorClientFilter.TumClientlar;
    private string _clientSearchText = string.Empty;

    public MonitorTabViewModel(IEnumerable<ClientViewModel> clients)
    {
        Clients = new ObservableCollection<ClientViewModel>(clients);
        PartyMembers = new ObservableCollection<MonitorPartyMemberViewModel>();
        PerformanceHistory = new ObservableCollection<PerformanceHistoryItemViewModel>();

        foreach (var client in Clients)
        {
            client.PropertyChanged += ClientOnPropertyChanged;
            client.PartyHeal.PropertyChanged += PartyHealOnPropertyChanged;
        }

        RebuildPartyMembers();
    }

    public string Header => "Izle";
    public bool ShowStatusDot => false;
    public ObservableCollection<ClientViewModel> Clients { get; }
    public ObservableCollection<MonitorPartyMemberViewModel> PartyMembers { get; }
    public ObservableCollection<PerformanceHistoryItemViewModel> PerformanceHistory { get; }
    public IEnumerable<MonitorClientFilter> ClientFilters { get; } = Enum.GetValues<MonitorClientFilter>();
    public IEnumerable<ClientViewModel> FilteredClients => Clients.Where(MatchesFilter).ToList();
    public string ClientOverview => $"Clientlar: {Clients.Count} toplam / {Clients.Count(client => client.IsRunning)} calisiyor / {Clients.Count(client => client.IsEnabled)} aktif";
    public string FilterOverview => $"Gorunen: {FilteredClients.Count()} / {Clients.Count}";
    public int TotalClientCount => Clients.Count;
    public int RunningClientCount => Clients.Count(client => client.IsRunning);
    public int EnabledClientCount => Clients.Count(client => client.IsEnabled);
    public int GuardClientCount => Clients.Count(client => client.Profile.Stats.CaptchaDetected);
    public int CriticalClientCount => Clients.Count(client => client.IsCritical);
    public string AverageLoopText
    {
        get
        {
            var loops = Clients
                .Select(client => client.Profile.Stats.LastLoopMs)
                .Where(loop => loop > 0)
                .ToList();
            return loops.Count == 0 ? "-" : $"{loops.Average():F0} ms";
        }
    }

    public string PerformanceRiskText
    {
        get
        {
            var advice = PerformanceAdvisorService.Analyze(Clients.Select(client => client.Profile).ToList());
            return advice.RiskScore switch
            {
                >= 70 => $"Yuksek {advice.RiskScore}/100",
                >= 35 => $"Orta {advice.RiskScore}/100",
                _ => $"Dusuk {advice.RiskScore}/100"
            };
        }
    }

    public string PerformanceAdvisorText
    {
        get
        {
            var advice = PerformanceAdvisorService.Analyze(Clients.Select(client => client.Profile).ToList());
            return $"{advice.Summary} / {string.Join(" | ", advice.Recommendations.Take(2))}";
        }
    }

    public string SlowClientOverview
    {
        get
        {
            var slowClients = Clients
                .Where(client => client.Profile.Stats.LastLoopMs >= 120)
                .OrderByDescending(client => client.Profile.Stats.LastLoopMs)
                .Take(4)
                .Select(client => $"{client.Name}: {client.Profile.Stats.LastLoopMs} ms")
                .ToList();
            return slowClients.Count == 0 ? "Yavas client yok" : string.Join(" / ", slowClients);
        }
    }

    public string TargetMissOverview
    {
        get
        {
            var missed = Clients
                .Where(client => client.Profile.Stats.ConsecutiveTargetMisses > 0)
                .Select(client => $"{client.Name}: {client.Profile.Stats.ConsecutiveTargetMisses}")
                .ToList();
            return missed.Count == 0 ? "Hedef kaybi yok" : string.Join(" / ", missed);
        }
    }

    public string LastInputOverview
    {
        get
        {
            var last = Clients
                .Where(client => client.Profile.Stats.LastInputAt != default)
                .OrderByDescending(client => client.Profile.Stats.LastInputAt)
                .FirstOrDefault();
            return last is null ? "Input yok" : $"{last.Name}: {last.LastInputText} ({last.LastInputAtText})";
        }
    }

    public string AlertOverview => Clients.Any(client => client.Profile.Stats.CaptchaDetected)
        ? "Mekanik Guard bekliyor"
        : Clients.Any(client => client.IsCritical)
            ? "Kritik can/mana uyarisi var"
            : "Tum clientlar normal";

    public string PerformanceHistorySummary => PerformanceHistory.Count == 0
        ? "Performans gecmisi icin henuz ornek yok."
        : $"{PerformanceHistory.Count} ornek / son risk {PerformanceHistory.First().RiskText} / ort. loop {PerformanceHistory.First().AverageLoopText}";

    public MonitorClientFilter SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            if (SetProperty(ref _selectedFilter, value))
            {
                RefreshOverview(force: true);
            }
        }
    }

    public string ClientSearchText
    {
        get => _clientSearchText;
        set
        {
            if (SetProperty(ref _clientSearchText, value ?? string.Empty))
            {
                RefreshOverview(force: true);
            }
        }
    }

    public void AddClient(ClientViewModel client)
    {
        Clients.Add(client);
        client.PropertyChanged += ClientOnPropertyChanged;
        client.PartyHeal.PropertyChanged += PartyHealOnPropertyChanged;
        RefreshOverview(force: true);
        RebuildPartyMembers();
    }

    public void RemoveClient(ClientViewModel client)
    {
        client.PropertyChanged -= ClientOnPropertyChanged;
        client.PartyHeal.PropertyChanged -= PartyHealOnPropertyChanged;
        Clients.Remove(client);
        RefreshOverview(force: true);
        RebuildPartyMembers();
    }

    public void ReplaceClients(IEnumerable<ClientViewModel> clients)
    {
        foreach (var client in Clients)
        {
            client.PropertyChanged -= ClientOnPropertyChanged;
            client.PartyHeal.PropertyChanged -= PartyHealOnPropertyChanged;
        }

        Clients.Clear();
        foreach (var client in clients)
        {
            Clients.Add(client);
            client.PropertyChanged += ClientOnPropertyChanged;
            client.PartyHeal.PropertyChanged += PartyHealOnPropertyChanged;
        }

        RefreshOverview(force: true);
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

        if (e.PropertyName is nameof(ClientViewModel.IsEnabled)
            or nameof(ClientViewModel.IsRunning)
            or nameof(ClientViewModel.IsCritical)
            or nameof(ClientViewModel.GroupName)
            or nameof(ClientViewModel.Name)
            or nameof(ClientViewModel.GuardStateText))
        {
            RefreshOverview(force: true);
            return;
        }

        if (e.PropertyName is nameof(ClientViewModel.LastInputText)
            or nameof(ClientViewModel.LastLoopText)
            or nameof(ClientViewModel.LastCaptureText)
            or nameof(ClientViewModel.LastOcrText)
            or nameof(ClientViewModel.LastErrorText))
        {
            RefreshOverview();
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

    public void RefreshOverview(bool force = false)
    {
        var now = DateTimeOffset.UtcNow;
        if (!force && now - _lastOverviewRefreshAt < TimeSpan.FromMilliseconds(500))
        {
            return;
        }

        _lastOverviewRefreshAt = now;
        CapturePerformanceSample(now, force);
        OnPropertyChanged(nameof(ClientOverview));
        if (force)
        {
            OnPropertyChanged(nameof(FilterOverview));
            OnPropertyChanged(nameof(FilteredClients));
        }
        OnPropertyChanged(nameof(TotalClientCount));
        OnPropertyChanged(nameof(RunningClientCount));
        OnPropertyChanged(nameof(EnabledClientCount));
        OnPropertyChanged(nameof(GuardClientCount));
        OnPropertyChanged(nameof(CriticalClientCount));
        OnPropertyChanged(nameof(AverageLoopText));
        OnPropertyChanged(nameof(PerformanceRiskText));
        OnPropertyChanged(nameof(PerformanceAdvisorText));
        OnPropertyChanged(nameof(SlowClientOverview));
        OnPropertyChanged(nameof(TargetMissOverview));
        OnPropertyChanged(nameof(LastInputOverview));
        OnPropertyChanged(nameof(AlertOverview));
        OnPropertyChanged(nameof(PerformanceHistorySummary));
    }

    private void CapturePerformanceSample(DateTimeOffset now, bool force)
    {
        if (!force && now - _lastPerformanceSampleAt < TimeSpan.FromSeconds(5))
        {
            return;
        }

        var loops = Clients
            .Select(client => client.Profile.Stats.LastLoopMs)
            .Where(loop => loop > 0)
            .ToList();
        var averageLoop = loops.Count == 0 ? 0 : loops.Average();
        var slowClients = Clients.Count(client => client.Profile.Stats.LastLoopMs >= 120);
        var advice = PerformanceAdvisorService.Analyze(Clients.Select(client => client.Profile).ToList());
        PerformanceHistory.Insert(0, new PerformanceHistoryItemViewModel(
            now,
            advice.RiskScore,
            averageLoop,
            slowClients,
            Clients.Count(client => client.IsRunning),
            Clients.Count));

        while (PerformanceHistory.Count > 30)
        {
            PerformanceHistory.RemoveAt(PerformanceHistory.Count - 1);
        }

        _lastPerformanceSampleAt = now;
    }

    private bool MatchesFilter(ClientViewModel client)
    {
        var matchesState = SelectedFilter switch
        {
            MonitorClientFilter.Calisanlar => client.IsRunning,
            MonitorClientFilter.Aktifler => client.IsEnabled,
            MonitorClientFilter.Hatalilar => !string.IsNullOrWhiteSpace(client.Profile.Stats.LastError) && client.Profile.Stats.LastError != "-",
            MonitorClientFilter.Kritikler => client.IsCritical,
            MonitorClientFilter.GuardBekleyenler => client.Profile.Stats.CaptchaDetected,
            _ => true
        };

        if (!matchesState)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(ClientSearchText))
        {
            return true;
        }

        var q = ClientSearchText.Trim();
        return client.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
            || client.GroupName.Contains(q, StringComparison.OrdinalIgnoreCase)
            || client.TargetSummary.Contains(q, StringComparison.OrdinalIgnoreCase)
            || client.StateText.Contains(q, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class PerformanceHistoryItemViewModel
{
    public PerformanceHistoryItemViewModel(DateTimeOffset capturedAtUtc, int riskScore, double averageLoopMs, int slowClientCount, int runningClientCount, int totalClientCount)
    {
        TimeText = capturedAtUtc.ToLocalTime().ToString("HH:mm:ss");
        RiskText = $"{riskScore}/100";
        AverageLoopText = averageLoopMs <= 0 ? "-" : $"{averageLoopMs:F0} ms";
        SlowClientText = $"{slowClientCount} yavas";
        RunningClientText = $"{runningClientCount}/{totalClientCount}";
    }

    public string TimeText { get; }
    public string RiskText { get; }
    public string AverageLoopText { get; }
    public string SlowClientText { get; }
    public string RunningClientText { get; }
}
