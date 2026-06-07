using System.Reflection;
using System.Net.Http;
using MacroApp.Licensing.Client.ApiClient;
using MacroApp.Licensing.Client.DeviceFingerprint;
using MacroApp.Licensing.Client.DeviceKeyStore;
using MacroApp.Licensing.Client.Integrity;
using MacroApp.Licensing.Client.LicenseGate;
using MacroApp.Licensing.Client.Options;
using MacroApp.Licensing.Client.SecureStorage;
using MacroApp.Licensing.Client.SessionManager;
using Microsoft.Extensions.Options;

namespace BabeMacro.UI.Services;

public sealed class LicensingRuntime
{
    public LicensingRuntime(
        ILicenseGate gate,
        ILicenseSessionManager sessionManager,
        ILicensingWorkflowService workflow)
    {
        Gate = gate;
        SessionManager = sessionManager;
        Workflow = workflow;
    }

    public ILicenseGate Gate { get; }
    public ILicenseSessionManager SessionManager { get; }
    public ILicensingWorkflowService Workflow { get; }
}

public static class LicensingCompositionRoot
{
    public static LicensingRuntime Create()
    {
        var options = new LicensingClientOptions
        {
            ApiBaseUri = new Uri(Environment.GetEnvironmentVariable("BABEMACRO_LICENSE_API_URL") ?? "http://localhost:5276"),
            AppVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0"
        };
        var wrappedOptions = Options.Create(options);

        ISecureStorage storage = new DpapiSecureStorage(wrappedOptions);
        IDeviceFingerprintService fingerprint = new WindowsDeviceFingerprintService();
        IDeviceKeyStoreService keys = new DeviceKeyStoreService(storage, wrappedOptions);
        IClientIntegrityService integrity = new ClientIntegrityService();
        ILicenseApiClient api = new LicenseApiClient(new HttpClient(), wrappedOptions);
        ILicenseSessionManager sessionManager = new LicenseSessionManager(storage, api, keys, fingerprint, integrity, wrappedOptions);
        ILicenseGate gate = new LicenseGate(sessionManager);
        ILicensingWorkflowService workflow = new LicensingWorkflowService(api, fingerprint, keys, integrity, sessionManager, wrappedOptions);

        return new LicensingRuntime(gate, sessionManager, workflow);
    }
}
