using System.IO;
using MacroApp.Licensing.Client.SessionManager;

namespace BabeMacro.UI.Services;

public sealed class LauncherDashboardInfo
{
    public string LicenseText { get; init; } = "Lisans bilgisi okunamadi.";
    public string ClientText { get; init; } = "Client hakki bilinmiyor.";
    public string ProfileText { get; init; } = "Profil bilgisi bekliyor.";
    public string UpdateText { get; init; } = "Guncelleme Hesap sekmesinden kontrol edilir.";
    public string LastModuleText { get; init; } = "Son modul yok.";

    public static LauncherDashboardInfo Create(ClientLicenseSession? session, string profilesDirectory, GameLauncherState state)
    {
        var now = DateTimeOffset.UtcNow;
        var licenseText = session is null
            ? "Aktif lisans oturumu yok."
            : $"{session.Plan} / bitis {session.LicenseExpiresAtUtc.ToLocalTime():dd.MM.yyyy HH:mm:ss}";
        var clientText = session is null
            ? "Client hakki: 3 varsayilan"
            : session.EffectiveMaxClients(now) == int.MaxValue
                ? $"Client hakki: sinirsiz / {session.UnlimitedClientsUntilUtc?.ToLocalTime():dd.MM.yyyy HH:mm:ss}"
                : $"Client hakki: {session.EffectiveMaxClients(now)}";
        var profileCount = Directory.Exists(profilesDirectory)
            ? Directory.EnumerateFiles(profilesDirectory, "*.json", SearchOption.TopDirectoryOnly).Count()
            : 0;
        var module = GameModuleCatalog.Modules.FirstOrDefault(item => string.Equals(item.Id, state.LastModuleId, StringComparison.OrdinalIgnoreCase));

        return new LauncherDashboardInfo
        {
            LicenseText = licenseText,
            ClientText = clientText,
            ProfileText = $"{profileCount} profil / {profilesDirectory}",
            UpdateText = $"Update manifest: {Environment.GetEnvironmentVariable("BABEMACRO_UPDATE_MANIFEST") ?? "local"}",
            LastModuleText = module is null ? "Son modul yok." : $"Son acilan: {module.DisplayName}"
        };
    }
}
