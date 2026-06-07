using MacroApp.Licensing.Client.DeviceFingerprint;
using MacroApp.Licensing.Client.DeviceKeyStore;
using MacroApp.Licensing.Client.Integrity;
using MacroApp.Licensing.Client.Options;
using MacroApp.Licensing.Client.SessionManager;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Contracts.SharedEnums;
using Microsoft.Extensions.Options;

namespace MacroApp.Licensing.Client.ApiClient;

public sealed class LicensingWorkflowService : ILicensingWorkflowService
{
    private readonly ILicenseApiClient _api;
    private readonly IDeviceFingerprintService _fingerprint;
    private readonly IDeviceKeyStoreService _keys;
    private readonly IClientIntegrityService _integrity;
    private readonly ILicenseSessionManager _sessions;
    private readonly LicensingClientOptions _options;

    public LicensingWorkflowService(
        ILicenseApiClient api,
        IDeviceFingerprintService fingerprint,
        IDeviceKeyStoreService keys,
        IClientIntegrityService integrity,
        ILicenseSessionManager sessions,
        IOptions<LicensingClientOptions> options)
    {
        _api = api;
        _fingerprint = fingerprint;
        _keys = keys;
        _integrity = integrity;
        _sessions = sessions;
        _options = options.Value;
    }

    public async Task<ClientLicenseSession> StartTrialAsync(string? email, string? password, CancellationToken cancellationToken)
    {
        var fingerprint = await _fingerprint.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);
        var publicKey = await _keys.GetOrCreatePublicKeyPemAsync(cancellationToken).ConfigureAwait(false);
        var response = await _api.StartTrialAsync(new StartTrialRequest(
            email,
            password,
            fingerprint.FingerprintHash,
            publicKey,
            Environment.MachineName,
            Environment.OSVersion.VersionString,
            _options.AppVersion), cancellationToken).ConfigureAwait(false);

        var session = LicenseSessionManager.FromResponse(response);
        await _sessions.SaveEncryptedSessionAsync(session, cancellationToken).ConfigureAwait(false);
        return session;
    }

    public async Task<ClientLicenseSession> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var fingerprint = await _fingerprint.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);
        var publicKey = await _keys.GetOrCreatePublicKeyPemAsync(cancellationToken).ConfigureAwait(false);
        var auth = await _api.LoginAsync(new LoginRequest(
            email,
            password,
            fingerprint.FingerprintHash,
            publicKey), cancellationToken).ConfigureAwait(false);

        var response = await _api.ResumeLicenseAsync(new ResumeLicenseRequest(
            fingerprint.FingerprintHash,
            publicKey,
            Environment.MachineName,
            Environment.OSVersion.VersionString,
            _options.AppVersion), auth.AccessToken, cancellationToken).ConfigureAwait(false);

        var session = LicenseSessionManager.FromResponse(response);
        await _sessions.SaveEncryptedSessionAsync(session, cancellationToken).ConfigureAwait(false);
        return session;
    }

    public async Task<ClientLicenseSession> ActivateLicenseAsync(string licenseKey, CancellationToken cancellationToken)
    {
        var fingerprint = await _fingerprint.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);
        var publicKey = await _keys.GetOrCreatePublicKeyPemAsync(cancellationToken).ConfigureAwait(false);
        var challenge = await _api.GetChallengeAsync(new ValidationChallengeRequest(Guid.Empty, Guid.Empty, DeviceChallengePurpose.ActivateLicense), cancellationToken).ConfigureAwait(false);
        var signature = await _keys.SignAsync(
            ClientSignaturePayloads.ForLicenseActivation(licenseKey, fingerprint.FingerprintHash, _options.AppVersion, challenge.Nonce),
            cancellationToken).ConfigureAwait(false);

        var response = await _api.ActivateLicenseAsync(new ActivateLicenseRequest(
            licenseKey,
            fingerprint.FingerprintHash,
            publicKey,
            Environment.MachineName,
            Environment.OSVersion.VersionString,
            _options.AppVersion,
            challenge.Nonce,
            signature), cancellationToken).ConfigureAwait(false);

        var session = LicenseSessionManager.FromResponse(response);
        await _sessions.SaveEncryptedSessionAsync(session, cancellationToken).ConfigureAwait(false);
        return session;
    }

    public async Task<ClientLicenseSession?> ValidateExistingSessionAsync(CancellationToken cancellationToken)
    {
        var session = await _sessions.LoadEncryptedSessionAsync(cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            return null;
        }

        var fingerprint = await _fingerprint.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);
        var integrityHash = await _integrity.ComputeCurrentIntegrityHashAsync(cancellationToken).ConfigureAwait(false);
        var challenge = await _api.GetChallengeAsync(new ValidationChallengeRequest(session.DeviceId, session.LicenseId, DeviceChallengePurpose.ValidateLicense), cancellationToken).ConfigureAwait(false);
        var timestamp = DateTimeOffset.UtcNow;
        var signature = await _keys.SignAsync(
            ClientSignaturePayloads.ForValidation(session.LicenseId, session.DeviceId, fingerprint.FingerprintHash, _options.AppVersion, timestamp, challenge.Nonce, integrityHash),
            cancellationToken).ConfigureAwait(false);

        var response = await _api.ValidateAsync(new ValidateLicenseRequest(
            session.LicenseId,
            session.DeviceId,
            fingerprint.FingerprintHash,
            _options.AppVersion,
            timestamp,
            challenge.Nonce,
            signature,
            integrityHash), cancellationToken).ConfigureAwait(false);

        var updated = LicenseSessionManager.FromResponse(response);
        await _sessions.SaveEncryptedSessionAsync(updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }
}
