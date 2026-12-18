using System.Windows;
using System.Windows.Input;
using System.Net.Http;
using System.Diagnostics;
using System.IO;
using MacroApp.Licensing.Client.ApiClient;
using MacroApp.Licensing.Client.SessionManager;
using BabeMacro.UI.Services;

namespace BabeMacro.UI.ViewModels;

public sealed class AccountTabViewModel : ObservableObject
{
    private readonly LicensingRuntime _licensing;
    private readonly LogViewModel _log;
    private readonly Func<Task> _stopWorkersAsync;
    private readonly Func<Task> _licenseChangedAsync;
    private readonly Func<Task<string>> _exportDiagnosticsAsync;
    private readonly UpdateManifestService _updateService = new();
    private string _licenseKey = string.Empty;
    private string _statusMessage = "Lisans bilgileri yukleniyor.";
    private string _updateStatus = "Guncelleme kontrol edilmedi.";
    private string _updateNotes = "-";
    private string _updateDetail = "-";
    private string _updateStage = "Bekliyor: kontrol edilmedi.";
    private string _preparedUpdatePath = "-";
    private string _updateManifestSource = "Manifest: tanimli degil.";
    private string _updateBackupDirectory = UpdateDirectories.BackupDirectory;
    private string _updateStagingDirectory = UpdateDirectories.StagingDirectory;
    private string _latestUpdateBackup = "Yedek yok.";
    private string _updateHistorySummary = "Update gecmisi bekliyor.";
    private UpdateManifest? _latestManifest;
    private PreparedUpdateResult? _preparedUpdate;
    private string _plan = "-";
    private string _licenseId = "-";
    private string _deviceId = "-";
    private string _expiresAt = "-";
    private string _remaining = "-";
    private string _clientEntitlement = "-";
    private string _sessionState = "-";

    public AccountTabViewModel(
        LicensingRuntime licensing,
        LogViewModel log,
        Func<Task> stopWorkersAsync,
        Func<Task>? licenseChangedAsync = null,
        Func<Task<string>>? exportDiagnosticsAsync = null)
    {
        _licensing = licensing;
        _log = log;
        _stopWorkersAsync = stopWorkersAsync;
        _licenseChangedAsync = licenseChangedAsync ?? (() => Task.CompletedTask);
        _exportDiagnosticsAsync = exportDiagnosticsAsync ?? (() => Task.FromResult(string.Empty));
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ExtendCommand = new AsyncRelayCommand(ExtendAsync, () => !string.IsNullOrWhiteSpace(LicenseKey));
        LogoutCommand = new AsyncRelayCommand(LogoutAsync);
        CheckUpdateCommand = new AsyncRelayCommand(CheckUpdateAsync);
        OpenUpdateCommand = new RelayCommand(OpenUpdate, () => !string.IsNullOrWhiteSpace(_latestManifest?.PackageUrl));
        DownloadUpdateCommand = new AsyncRelayCommand(DownloadUpdateAsync, () => _latestManifest is not null);
        OpenUpdateBackupFolderCommand = new RelayCommand(() => OpenFolder(UpdateDirectories.BackupDirectory));
        OpenUpdateStagingFolderCommand = new RelayCommand(() => OpenFolder(UpdateDirectories.StagingDirectory));
        ExportDiagnosticsCommand = new AsyncRelayCommand(ExportDiagnosticsAsync);
        RefreshUpdateStorageSummary();
        _ = RefreshAsync();
    }

    public string Header => "Hesap";
    public bool ShowStatusDot => false;
    public ICommand RefreshCommand { get; }
    public ICommand ExtendCommand { get; }
    public ICommand LogoutCommand { get; }
    public ICommand CheckUpdateCommand { get; }
    public ICommand OpenUpdateCommand { get; }
    public ICommand DownloadUpdateCommand { get; }
    public ICommand OpenUpdateBackupFolderCommand { get; }
    public ICommand OpenUpdateStagingFolderCommand { get; }
    public ICommand ExportDiagnosticsCommand { get; }

    public string AppVersion => _updateService.CurrentVersion;

    public string LicenseKey
    {
        get => _licenseKey;
        set
        {
            if (SetProperty(ref _licenseKey, value))
            {
                if (ExtendCommand is AsyncRelayCommand command)
                {
                    command.RaiseCanExecuteChanged();
                }
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string UpdateStatus
    {
        get => _updateStatus;
        private set => SetProperty(ref _updateStatus, value);
    }

    public string UpdateNotes
    {
        get => _updateNotes;
        private set => SetProperty(ref _updateNotes, value);
    }

    public string UpdateDetail
    {
        get => _updateDetail;
        private set => SetProperty(ref _updateDetail, value);
    }

    public string UpdateStage
    {
        get => _updateStage;
        private set => SetProperty(ref _updateStage, value);
    }

    public string PreparedUpdatePath
    {
        get => _preparedUpdatePath;
        private set => SetProperty(ref _preparedUpdatePath, value);
    }

    public string UpdateManifestSource
    {
        get => _updateManifestSource;
        private set => SetProperty(ref _updateManifestSource, value);
    }

    public string UpdateBackupDirectory
    {
        get => _updateBackupDirectory;
        private set => SetProperty(ref _updateBackupDirectory, value);
    }

    public string UpdateStagingDirectory
    {
        get => _updateStagingDirectory;
        private set => SetProperty(ref _updateStagingDirectory, value);
    }

    public string LatestUpdateBackup
    {
        get => _latestUpdateBackup;
        private set => SetProperty(ref _latestUpdateBackup, value);
    }

    public string UpdateHistorySummary
    {
        get => _updateHistorySummary;
        private set => SetProperty(ref _updateHistorySummary, value);
    }

    public string Plan
    {
        get => _plan;
        private set => SetProperty(ref _plan, value);
    }

    public string LicenseId
    {
        get => _licenseId;
        private set => SetProperty(ref _licenseId, value);
    }

    public string DeviceId
    {
        get => _deviceId;
        private set => SetProperty(ref _deviceId, value);
    }

    public string ExpiresAt
    {
        get => _expiresAt;
        private set => SetProperty(ref _expiresAt, value);
    }

    public string Remaining
    {
        get => _remaining;
        private set => SetProperty(ref _remaining, value);
    }

    public string ClientEntitlement
    {
        get => _clientEntitlement;
        private set => SetProperty(ref _clientEntitlement, value);
    }

    public string SessionState
    {
        get => _sessionState;
        private set => SetProperty(ref _sessionState, value);
    }

    private async Task RefreshAsync()
    {
        try
        {
            var session = await _licensing.Workflow.ValidateExistingSessionAsync(CancellationToken.None).ConfigureAwait(true)
                          ?? await _licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true);
            ApplySession(session);
            StatusMessage = session is null ? "Aktif lisans oturumu yok." : "Lisans bilgileri guncellendi.";
        }
        catch (Exception ex) when (ex is LicenseApiException or HttpRequestException or TaskCanceledException)
        {
            var session = await _licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true);
            ApplySession(session);
            StatusMessage = session is null ? "Lisans bilgisi okunamadi." : "Sunucuya ulasilamadi, lokal lisans bilgisi gosteriliyor.";
            _log.Error("Hesap", StatusMessage, ex);
        }
    }

    private async Task ExtendAsync()
    {
        try
        {
            StatusMessage = "Key kontrol ediliyor.";
            var session = await _licensing.Workflow.ActivateLicenseAsync(LicenseKey.Trim(), CancellationToken.None).ConfigureAwait(true);
            LicenseKey = string.Empty;
            ApplySession(session);
            await _licenseChangedAsync().ConfigureAwait(true);
            StatusMessage = "Sure basariyla uzatildi.";
            _log.Info("Hesap", $"Lisans suresi uzatildi. Yeni bitis: {ExpiresAt}");
        }
        catch (Exception ex) when (ex is LicenseApiException or HttpRequestException or TaskCanceledException)
        {
            StatusMessage = ex is LicenseApiException apiException ? apiException.Message : "Key aktivasyonu basarisiz.";
            _log.Error("Hesap", StatusMessage, ex);
        }
    }

    private async Task LogoutAsync()
    {
        await _stopWorkersAsync().ConfigureAwait(true);
        await _licensing.SessionManager.StopHeartbeatLoopAsync().ConfigureAwait(true);
        await _licensing.SessionManager.ClearSessionAsync(CancellationToken.None).ConfigureAwait(true);
        StatusMessage = "Cikis yapildi.";
        _log.Info("Hesap", "Lisans oturumu temizlendi.");
        Application.Current.Shutdown();
    }

    private async Task CheckUpdateAsync()
    {
        UpdateStage = "1/4 Manifest kontrol ediliyor.";
        var result = await _updateService.CheckAsync(CancellationToken.None).ConfigureAwait(true);
        _latestManifest = result.Manifest;
        UpdateStatus = string.IsNullOrWhiteSpace(result.ManifestSource)
            ? result.Message
            : $"{result.Message} ({result.ManifestSource})";
        UpdateManifestSource = string.IsNullOrWhiteSpace(result.ManifestSource)
            ? "Manifest: tanimli degil. BABEMACRO_UPDATE_MANIFEST veya dist/latest.json bekleniyor."
            : $"Manifest: {result.ManifestSource}";
        UpdateNotes = result.Manifest is null
            ? "-"
            : string.Join(" | ", result.Manifest.Notes.DefaultIfEmpty("Not yok."));
        UpdateDetail = result.Manifest is null
            ? "-"
            : $"Surum {result.Manifest.Version} / Kanal {result.Manifest.Channel} / Boyut {FormatBytes(result.Manifest.SizeBytes)} / Yayin {result.Manifest.ReleasedAtUtc?.ToLocalTime():dd.MM.yyyy HH:mm:ss}";
        (OpenUpdateCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (DownloadUpdateCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();

        if (result.IsFailure)
        {
            UpdateStage = "Kontrol tamamlanamadi.";
            _log.Warn("Update", result.Message);
        }
        else
        {
            UpdateStage = result.IsUpdateAvailable ? "2/4 Yeni surum bulundu, indirilmeye hazir." : "Guncel: kurulum gerekmiyor.";
            _log.Info("Update", result.Message);
        }

        RefreshUpdateStorageSummary();
    }

    private void OpenUpdate()
    {
        if (UpdateManifestService.TryOpenPackage(_latestManifest))
        {
            return;
        }

        StatusMessage = "Indirilecek paket adresi manifestte yok.";
    }

    private async Task DownloadUpdateAsync()
    {
        if (_latestManifest is null)
        {
            await CheckUpdateAsync().ConfigureAwait(true);
        }

        if (_latestManifest is null)
        {
            UpdateStatus = "Guncellenecek manifest bulunamadi.";
            return;
        }

        UpdateStatus = "Guncelleme indiriliyor.";
        UpdateStage = "2/4 Paket indiriliyor.";
        _preparedUpdate = await _updateService.DownloadAndPrepareAsync(_latestManifest, CancellationToken.None).ConfigureAwait(true);
        UpdateStatus = _preparedUpdate.Message;
        PreparedUpdatePath = _preparedUpdate.IsReady ? _preparedUpdate.PackagePath : "-";
        RefreshUpdateStorageSummary();
        if (!_preparedUpdate.IsReady)
        {
            UpdateStage = "Indirme/dogrulama basarisiz.";
            _log.Warn("Update", _preparedUpdate.Message);
            return;
        }

        UpdateStage = "3/4 Paket dogrulandi, kurulum baslatiliyor.";
        _log.Warn("Update", $"Guncelleme kurulumu baslatiliyor: {_preparedUpdate.PackagePath}");
        await _stopWorkersAsync().ConfigureAwait(true);
        await _licensing.SessionManager.StopHeartbeatLoopAsync().ConfigureAwait(true);
        if (UpdateManifestService.TryRunPreparedUpdate(_preparedUpdate))
        {
            UpdateStage = "4/4 Kurulum yardimcisi calisti, uygulama kapaniyor.";
            Application.Current.Shutdown();
        }
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes <= 0)
        {
            return "-";
        }

        return bytes >= 1024 * 1024
            ? $"{bytes / 1024d / 1024d:F1} MB"
            : $"{bytes / 1024d:F1} KB";
    }

    private static void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo(path)
        {
            UseShellExecute = true
        });
    }

    private void RefreshUpdateStorageSummary()
    {
        Directory.CreateDirectory(UpdateDirectories.StagingDirectory);
        Directory.CreateDirectory(UpdateDirectories.BackupDirectory);
        UpdateStagingDirectory = UpdateDirectories.StagingDirectory;
        UpdateBackupDirectory = UpdateDirectories.BackupDirectory;
        LatestUpdateBackup = Directory
            .EnumerateFiles(UpdateDirectories.BackupDirectory, "BabeMacro-backup-*.exe")
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Select(file => $"{file.Name} / {file.LastWriteTime:dd.MM.yyyy HH:mm:ss} / {FormatBytes(file.Length)}")
            .FirstOrDefault() ?? "Yedek yok.";
        var stagedPackages = Directory.EnumerateFiles(UpdateDirectories.StagingDirectory, "BabeMacro-*.exe").Count();
        var backups = Directory.EnumerateFiles(UpdateDirectories.BackupDirectory, "BabeMacro-backup-*.exe").Count();
        UpdateHistorySummary = $"{stagedPackages} staged paket / {backups} rollback yedegi";
    }

    private async Task ExportDiagnosticsAsync()
    {
        try
        {
            var path = await _exportDiagnosticsAsync().ConfigureAwait(true);
            StatusMessage = string.IsNullOrWhiteSpace(path)
                ? "Diagnostics paketi olusturulamadi."
                : $"Diagnostics paketi hazir: {path}";
            if (!string.IsNullOrWhiteSpace(path))
            {
                _log.Warn("Diagnostics", StatusMessage);
                Process.Start(new ProcessStartInfo(Path.GetDirectoryName(path)!)
                {
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Diagnostics paketi alinamadi: {ex.Message}";
            _log.Error("Diagnostics", StatusMessage, ex);
        }
    }

    private void ApplySession(ClientLicenseSession? session)
    {
        if (session is null)
        {
            Plan = "-";
            LicenseId = "-";
            DeviceId = "-";
            ExpiresAt = "-";
            Remaining = "-";
            ClientEntitlement = "-";
            SessionState = "Oturum yok";
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var remaining = session.LicenseExpiresAtUtc - now;
        if (remaining < TimeSpan.Zero)
        {
            remaining = TimeSpan.Zero;
        }

        Plan = session.Plan.ToString();
        LicenseId = session.LicenseId.ToString("D");
        DeviceId = session.DeviceId.ToString("D");
        ExpiresAt = session.LicenseExpiresAtUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");
        Remaining = $"{(int)remaining.TotalDays} gun {remaining.Hours} saat {remaining.Minutes} dakika";
        ClientEntitlement = session.EffectiveMaxClients(now) == int.MaxValue
            ? $"Sinirsiz client aktif (30 gunluk paket bitis: {session.UnlimitedClientsUntilUtc?.ToLocalTime():dd.MM.yyyy HH:mm:ss}). 7/15 gunluk keyler bu yetkiyi uzatmaz."
            : $"{session.EffectiveMaxClients(now)} client. Sinirsiz client icin 30 gunluk key gerekir; 7/15 gunluk keyler sadece lisans suresini uzatir.";
        SessionState = session.IsOnlineSessionValid(now)
            ? $"Online oturum aktif, token bitis: {session.SessionExpiresAtUtc.ToLocalTime():dd.MM.yyyy HH:mm:ss}"
            : $"Offline grace: {session.OfflineGraceUntilUtc.ToLocalTime():dd.MM.yyyy HH:mm:ss}";
    }
}
