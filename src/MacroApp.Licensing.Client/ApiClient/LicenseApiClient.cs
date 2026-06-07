using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using MacroApp.Licensing.Client.Options;
using MacroLicense.Contracts.RequestResponseContracts;
using Microsoft.Extensions.Options;

namespace MacroApp.Licensing.Client.ApiClient;

public sealed class LicenseApiClient : ILicenseApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;

    public LicenseApiClient(HttpClient http, IOptions<LicensingClientOptions> options)
    {
        _http = http;
        _http.BaseAddress ??= options.Value.ApiBaseUri;
    }

    public Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        return PostAsync<AuthResponse>("api/auth/register", request, cancellationToken);
    }

    public Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        return PostAsync<AuthResponse>("api/auth/login", request, cancellationToken);
    }

    public Task<LicenseSessionResponse> StartTrialAsync(StartTrialRequest request, CancellationToken cancellationToken)
    {
        return PostAsync<LicenseSessionResponse>("api/licenses/trial/start", request, cancellationToken);
    }

    public Task<LicenseSessionResponse> ActivateLicenseAsync(ActivateLicenseRequest request, CancellationToken cancellationToken)
    {
        return PostAsync<LicenseSessionResponse>("api/licenses/activate", request, cancellationToken);
    }

    public Task<LicenseSessionResponse> ResumeLicenseAsync(ResumeLicenseRequest request, string accessToken, CancellationToken cancellationToken)
    {
        return PostAsync<LicenseSessionResponse>("api/licenses/resume", request, cancellationToken, accessToken);
    }

    public Task<ValidationChallengeResponse> GetChallengeAsync(ValidationChallengeRequest request, CancellationToken cancellationToken)
    {
        return PostAsync<ValidationChallengeResponse>("api/licenses/validate/challenge", request, cancellationToken);
    }

    public Task<LicenseSessionResponse> ValidateAsync(ValidateLicenseRequest request, CancellationToken cancellationToken)
    {
        return PostAsync<LicenseSessionResponse>("api/licenses/validate", request, cancellationToken);
    }

    public Task<LicenseSessionResponse> HeartbeatAsync(HeartbeatRequest request, CancellationToken cancellationToken)
    {
        return PostAsync<LicenseSessionResponse>("api/licenses/heartbeat", request, cancellationToken);
    }

    private async Task<T> PostAsync<T>(string path, object body, CancellationToken cancellationToken, string? accessToken = null)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };
        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        using var response = await _http.SendAsync(message, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions, cancellationToken).ConfigureAwait(false);
            throw new LicenseApiException(error?.Code ?? response.StatusCode.ToString(), error?.Message ?? "License API request failed.");
        }

        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken).ConfigureAwait(false);
        return result ?? throw new LicenseApiException("EmptyResponse", "License API returned an empty response.");
    }
}

public sealed class LicenseApiException : Exception
{
    public LicenseApiException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
