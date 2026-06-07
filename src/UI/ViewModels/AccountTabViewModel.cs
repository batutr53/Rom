using System.Windows;
using System.Windows.Input;
using System.Net.Http;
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
    private string _licenseKey = string.Empty;
    private string _statusMessage = "Lisans bilgileri yukleniyor.";
    private string _plan = "-";
    private string _licenseId = "-";
    private string _deviceId = "-";
    private string _expiresAt = "-";
    private string _remaining = "-";
    private string _clientEntitlement = "-";
    private string _sessionState = "-";

    public AccountTabViewModel(LicensingRuntime licensing, LogViewModel log, Func<Task> stopWorkersAsync, Func<Task>? licenseChangedAsync = null)
    {
        _licensing = licensing;
        _log = log;
        _stopWorkersAsync = stopWorkersAsync;
        _licenseChangedAsync = licenseChangedAsync ?? (() => Task.CompletedTask);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ExtendCommand = new AsyncRelayCommand(ExtendAsync, () => !string.IsNullOrWhiteSpace(LicenseKey));
        LogoutCommand = new AsyncRelayCommand(LogoutAsync);
        _ = RefreshAsync();
    }

    public string Header => "Hesap";
    public bool ShowStatusDot => false;
    public ICommand RefreshCommand { get; }
    public ICommand ExtendCommand { get; }
    public ICommand LogoutCommand { get; }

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
            ? $"Sinirsiz client (30 gunluk paket, bitis: {session.UnlimitedClientsUntilUtc?.ToLocalTime():dd.MM.yyyy HH:mm:ss})"
            : $"{session.EffectiveMaxClients(now)} client";
        SessionState = session.IsOnlineSessionValid(now)
            ? $"Online oturum aktif, token bitis: {session.SessionExpiresAtUtc.ToLocalTime():dd.MM.yyyy HH:mm:ss}"
            : $"Offline grace: {session.OfflineGraceUntilUtc.ToLocalTime():dd.MM.yyyy HH:mm:ss}";
    }
}
