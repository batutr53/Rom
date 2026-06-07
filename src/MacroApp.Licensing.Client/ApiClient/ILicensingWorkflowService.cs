using MacroApp.Licensing.Client.SessionManager;

namespace MacroApp.Licensing.Client.ApiClient;

public interface ILicensingWorkflowService
{
    Task<ClientLicenseSession> StartTrialAsync(string? email, string? password, CancellationToken cancellationToken);
    Task<ClientLicenseSession> LoginAsync(string email, string password, CancellationToken cancellationToken);
    Task<ClientLicenseSession> ActivateLicenseAsync(string licenseKey, CancellationToken cancellationToken);
    Task<ClientLicenseSession?> ValidateExistingSessionAsync(CancellationToken cancellationToken);
}
