using System.Text.Json;
using MacroApp.Licensing.Client.ApiClient;
using MacroApp.Licensing.Client.DeviceFingerprint;
using MacroApp.Licensing.Client.DeviceKeyStore;
using MacroApp.Licensing.Client.Integrity;
using MacroApp.Licensing.Client.Options;
using MacroApp.Licensing.Client.SecureStorage;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Contracts.SharedEnums;
using Microsoft.Extensions.Options;

namespace MacroApp.Licensing.Client.SessionManager;

public sealed class LicenseSessionManager : ILicenseSessionManager
{
    private readonly ISecureStorage _storage;
    private readonly ILicenseApiClient _api;
    private readonly IDeviceKeyStoreService _keys;
    private readonly IDeviceFingerprintService _fingerprint;
    private readonly IClientIntegrityService _integrity;
    private readonly LicensingClientOptions _options;
    private CancellationTokenSource? _heartbeatCts;
    private Task? _heartbeatTask;

    public LicenseSessionManager(
        ISecureStorage storage,
        ILicenseApiClient api,
        IDeviceKeyStoreService keys,
        IDeviceFingerprintService fingerprint,
        IClientIntegrityService integrity,
        IOptions<LicensingClientOptions> options)
    {
        _storage = storage;
        _api = api;
        _keys = keys;
        _fingerprint = fingerprint;
        _integrity = integrity;
        _options = options.Value;
    }

    public event EventHandler<LicenseInvalidatedEventArgs>? LicenseInvalidated;

    public async Task<ClientLicenseSession?> LoadEncryptedSessionAsync(CancellationToken cancellationToken)
    {
        var data = await _storage.LoadAsync(_options.SessionFileName, cancellationToken).ConfigureAwait(false);
        return data is null ? null : JsonSerializer.Deserialize<ClientLicenseSession>(data);
    }

    public Task SaveEncryptedSessionAsync(ClientLicenseSession session, CancellationToken cancellationToken)
    {
        var data = JsonSerializer.SerializeToUtf8Bytes(session);
        return _storage.SaveAsync(_options.SessionFileName, data, cancellationToken);
    }

    public Task ClearSessionAsync(CancellationToken cancellationToken)
    {
        return _storage.DeleteAsync(_options.SessionFileName, cancellationToken);
    }

    public async Task<ClientLicenseSession?> RefreshIfNeededAsync(CancellationToken cancellationToken)
    {
        var session = await LoadEncryptedSessionAsync(cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        if (session.SessionExpiresAtUtc - now > _options.RefreshBeforeExpiry)
        {
            return session;
        }

        return await HeartbeatOnceAsync(session, cancellationToken).ConfigureAwait(false);
    }

    public Task StartHeartbeatLoopAsync(CancellationToken cancellationToken)
    {
        if (_heartbeatTask is { IsCompleted: false })
        {
            return Task.CompletedTask;
        }

        _heartbeatCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _heartbeatTask = Task.Run(() => HeartbeatLoopAsync(_heartbeatCts.Token), CancellationToken.None);
        return Task.CompletedTask;
    }

    public async Task StopHeartbeatLoopAsync()
    {
        if (_heartbeatCts is null)
        {
            return;
        }

        _heartbeatCts.Cancel();
        if (_heartbeatTask is not null)
        {
            try
            {
                await _heartbeatTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private async Task HeartbeatLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var delay = _options.HeartbeatInterval + TimeSpan.FromMilliseconds(Random.Shared.Next(0, (int)Math.Max(1, _options.HeartbeatJitter.TotalMilliseconds)));
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            var session = await LoadEncryptedSessionAsync(cancellationToken).ConfigureAwait(false);
            if (session is null)
            {
                RaiseInvalidated("No local license session.");
                continue;
            }

            try
            {
                await HeartbeatOnceAsync(session, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or LicenseApiException or TaskCanceledException)
            {
                if (!session.IsWithinOfflineGrace(DateTimeOffset.UtcNow))
                {
                    await ClearSessionAsync(cancellationToken).ConfigureAwait(false);
                    RaiseInvalidated("License heartbeat failed and offline grace expired.");
                }
            }
        }
    }

    private async Task<ClientLicenseSession> HeartbeatOnceAsync(ClientLicenseSession session, CancellationToken cancellationToken)
    {
        var challenge = await _api.GetChallengeAsync(new ValidationChallengeRequest(session.DeviceId, session.LicenseId, DeviceChallengePurpose.Heartbeat), cancellationToken).ConfigureAwait(false);
        var timestamp = DateTimeOffset.UtcNow;
        var integrityHash = await _integrity.ComputeCurrentIntegrityHashAsync(cancellationToken).ConfigureAwait(false);
        var signature = await _keys.SignAsync(
            ClientSignaturePayloads.ForHeartbeat(session.LicenseId, session.DeviceId, session.SessionToken, _options.AppVersion, timestamp, challenge.Nonce, integrityHash),
            cancellationToken).ConfigureAwait(false);

        var response = await _api.HeartbeatAsync(new HeartbeatRequest(
            session.LicenseId,
            session.DeviceId,
            session.SessionToken,
            timestamp,
            challenge.Nonce,
            signature,
            _options.AppVersion,
            integrityHash), cancellationToken).ConfigureAwait(false);

        if (!response.IsValid)
        {
            await ClearSessionAsync(cancellationToken).ConfigureAwait(false);
            RaiseInvalidated(response.Reason ?? "License heartbeat returned invalid.");
            throw new LicenseApiException("LicenseInvalid", response.Reason ?? "License invalid.");
        }

        var updated = FromResponse(response);
        await SaveEncryptedSessionAsync(updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public static ClientLicenseSession FromResponse(LicenseSessionResponse response)
    {
        return new ClientLicenseSession(
            response.LicenseId,
            response.DeviceId,
            response.Plan,
            response.ExpiresAtUtc,
            response.SessionToken,
            response.SessionExpiresAtUtc,
            response.OfflineGraceUntilUtc,
            response.MaxClients,
            response.UnlimitedClients,
            response.UnlimitedClientsUntilUtc,
            response.Features,
            response.ServerTimeUtc,
            DateTimeOffset.UtcNow);
    }

    private void RaiseInvalidated(string reason)
    {
        LicenseInvalidated?.Invoke(this, new LicenseInvalidatedEventArgs(reason));
    }
}
