using MacroApp.Licensing.Client.ApiClient;
using MacroApp.Licensing.Client.DeviceFingerprint;
using MacroApp.Licensing.Client.DeviceKeyStore;
using MacroApp.Licensing.Client.Integrity;
using MacroApp.Licensing.Client.LicenseGate;
using MacroApp.Licensing.Client.Options;
using MacroApp.Licensing.Client.SecureStorage;
using MacroApp.Licensing.Client.SessionManager;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MacroApp.Licensing.Client;

public static class DependencyInjection
{
    public static IServiceCollection AddMacroAppLicensingClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LicensingClientOptions>(configuration.GetSection("Licensing"));
        services.AddSingleton<ISecureStorage, DpapiSecureStorage>();
        services.AddSingleton<IDeviceFingerprintService, WindowsDeviceFingerprintService>();
        services.AddSingleton<IDeviceKeyStoreService, DeviceKeyStoreService>();
        services.AddSingleton<IClientIntegrityService, ClientIntegrityService>();
        services.AddSingleton<ILicenseSessionManager, LicenseSessionManager>();
        services.AddSingleton<ILicenseGate, LicenseGate.LicenseGate>();
        services.AddSingleton<ILicensingWorkflowService, LicensingWorkflowService>();
        services.AddHttpClient<ILicenseApiClient, LicenseApiClient>();
        return services;
    }
}
