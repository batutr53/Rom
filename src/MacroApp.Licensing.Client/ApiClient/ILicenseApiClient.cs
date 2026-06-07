using MacroLicense.Contracts.RequestResponseContracts;

namespace MacroApp.Licensing.Client.ApiClient;

public interface ILicenseApiClient
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<LicenseSessionResponse> StartTrialAsync(StartTrialRequest request, CancellationToken cancellationToken);
    Task<LicenseSessionResponse> ActivateLicenseAsync(ActivateLicenseRequest request, CancellationToken cancellationToken);
    Task<LicenseSessionResponse> ResumeLicenseAsync(ResumeLicenseRequest request, string accessToken, CancellationToken cancellationToken);
    Task<ValidationChallengeResponse> GetChallengeAsync(ValidationChallengeRequest request, CancellationToken cancellationToken);
    Task<LicenseSessionResponse> ValidateAsync(ValidateLicenseRequest request, CancellationToken cancellationToken);
    Task<LicenseSessionResponse> HeartbeatAsync(HeartbeatRequest request, CancellationToken cancellationToken);
}
