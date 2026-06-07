using System.IdentityModel.Tokens.Jwt;
using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Common;
using MacroLicense.Application.DTOs;
using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Domain.Entities;
using MacroLicense.Domain.Enums;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MacroLicense.Infrastructure.Services;

public sealed class LicenseValidationService : ILicenseValidationService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly IDeviceSignatureVerifier _signatureVerifier;
    private readonly INonceStore _nonceStore;
    private readonly LicenseSessionIssuer _sessions;
    private readonly IAuditLogService _audit;
    private readonly LicenseSecurityOptions _options;

    public LicenseValidationService(
        AppDbContext db,
        IClock clock,
        IDeviceSignatureVerifier signatureVerifier,
        INonceStore nonceStore,
        LicenseSessionIssuer sessions,
        IAuditLogService audit,
        IOptions<LicenseSecurityOptions> options)
    {
        _db = db;
        _clock = clock;
        _signatureVerifier = signatureVerifier;
        _nonceStore = nonceStore;
        _sessions = sessions;
        _audit = audit;
        _options = options.Value;
    }

    public async Task<Result<LicenseSessionResponse>> ValidateAsync(ValidateLicenseRequest request, RequestContext context, CancellationToken cancellationToken)
    {
        var challenge = await GetUsableChallengeAsync(DeviceChallengePurpose.ValidateLicense, request.DeviceId, request.Nonce, context.IpHash, cancellationToken).ConfigureAwait(false);
        if (challenge is null)
        {
            return Result<LicenseSessionResponse>.Failure("ReplayDetected", "Challenge nonce is invalid, expired, or already used.");
        }

        if (!IsTimestampAllowed(request.TimestampUtc))
        {
            return Result<LicenseSessionResponse>.Failure("TimestampInvalid", "Request timestamp is outside allowed clock skew.");
        }

        var device = await _db.Devices.FirstOrDefaultAsync(x => x.Id == request.DeviceId, cancellationToken).ConfigureAwait(false);
        if (device is null || device.DeviceFingerprintHash != request.DeviceFingerprintHash || device.IsBlocked)
        {
            return Result<LicenseSessionResponse>.Failure("DeviceInvalid", "Device is not allowed.");
        }

        if (!IsClientVersionAllowed(request.AppVersion))
        {
            return Result<LicenseSessionResponse>.Failure("ForceUpdateRequired", "Client version is below the minimum supported version.");
        }

        var payload = DeviceSignaturePayloads.ForValidation(request.LicenseId, request.DeviceId, request.DeviceFingerprintHash, request.AppVersion, request.TimestampUtc, request.Nonce, request.ClientIntegrityHash);
        if (!_signatureVerifier.VerifyPemSignature(device.DevicePublicKeyPem, payload, request.Signature))
        {
            await _audit.WriteAsync(new AuditLogEntry(context.UserId, device.Id, request.LicenseId, "InvalidValidationSignature", "Warning", context.IpHash, "License validation signature failed.", null), cancellationToken).ConfigureAwait(false);
            return Result<LicenseSessionResponse>.Failure("SignatureInvalid", "Device signature is invalid.");
        }

        var validation = await ValidateLicenseBindingAsync(request.LicenseId, request.DeviceId, cancellationToken).ConfigureAwait(false);
        if (!validation.Succeeded || validation.Value is null)
        {
            return Result<LicenseSessionResponse>.Failure(validation.Code, validation.Message);
        }

        challenge.UsedAtUtc = _clock.UtcNow;
        await _nonceStore.MarkUsedAsync(DeviceChallengePurpose.ValidateLicense.ToString(), request.Nonce, TimeSpan.FromMinutes(10), cancellationToken).ConfigureAwait(false);

        var suspicious = _options.RequireIntegrityCheck && string.IsNullOrWhiteSpace(request.ClientIntegrityHash);
        var response = _sessions.Issue(validation.Value, device, validation.Value.UserId, request.AppVersion, request.ClientIntegrityHash, suspicious);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        if (suspicious)
        {
            await _audit.WriteAsync(new AuditLogEntry(context.UserId, device.Id, request.LicenseId, "ClientIntegrityMissing", "Warning", context.IpHash, "Client did not send integrity hash.", null), cancellationToken).ConfigureAwait(false);
        }

        return Result<LicenseSessionResponse>.Success(response);
    }

    public async Task<Result<LicenseSessionResponse>> HeartbeatAsync(HeartbeatRequest request, RequestContext context, CancellationToken cancellationToken)
    {
        var challenge = await GetUsableChallengeAsync(DeviceChallengePurpose.Heartbeat, request.DeviceId, request.Nonce, context.IpHash, cancellationToken).ConfigureAwait(false);
        if (challenge is null)
        {
            return Result<LicenseSessionResponse>.Failure("ReplayDetected", "Heartbeat nonce is invalid, expired, or already used.");
        }

        if (!IsTimestampAllowed(request.TimestampUtc))
        {
            return Result<LicenseSessionResponse>.Failure("TimestampInvalid", "Request timestamp is outside allowed clock skew.");
        }

        var device = await _db.Devices.FirstOrDefaultAsync(x => x.Id == request.DeviceId, cancellationToken).ConfigureAwait(false);
        if (device is null || device.IsBlocked)
        {
            return Result<LicenseSessionResponse>.Failure("DeviceInvalid", "Device is not allowed.");
        }

        if (!IsClientVersionAllowed(request.AppVersion))
        {
            return Result<LicenseSessionResponse>.Failure("ForceUpdateRequired", "Client version is below the minimum supported version.");
        }

        var payload = DeviceSignaturePayloads.ForHeartbeat(request.LicenseId, request.DeviceId, request.SessionToken, request.AppVersion, request.TimestampUtc, request.Nonce, request.ClientIntegrityHash);
        if (!_signatureVerifier.VerifyPemSignature(device.DevicePublicKeyPem, payload, request.Signature))
        {
            await _audit.WriteAsync(new AuditLogEntry(context.UserId, device.Id, request.LicenseId, "InvalidHeartbeatSignature", "Warning", context.IpHash, "Heartbeat signature failed.", null), cancellationToken).ConfigureAwait(false);
            return Result<LicenseSessionResponse>.Failure("SignatureInvalid", "Device signature is invalid.");
        }

        var tokenId = TryReadTokenId(request.SessionToken);
        if (tokenId is null)
        {
            return Result<LicenseSessionResponse>.Failure("SessionInvalid", "Session token is malformed.");
        }

        var currentSession = await _db.LicenseSessions.FirstOrDefaultAsync(
            x => x.SessionTokenId == tokenId && x.LicenseId == request.LicenseId && x.DeviceId == request.DeviceId && x.RevokedAtUtc == null,
            cancellationToken).ConfigureAwait(false);
        if (currentSession is null || currentSession.ExpiresAtUtc < _clock.UtcNow)
        {
            return Result<LicenseSessionResponse>.Failure("SessionExpired", "Session token is expired or revoked.");
        }

        var validation = await ValidateLicenseBindingAsync(request.LicenseId, request.DeviceId, cancellationToken).ConfigureAwait(false);
        if (!validation.Succeeded || validation.Value is null)
        {
            return Result<LicenseSessionResponse>.Failure(validation.Code, validation.Message);
        }

        currentSession.LastHeartbeatAtUtc = _clock.UtcNow;
        currentSession.ClientIntegrityHash = request.ClientIntegrityHash;
        challenge.UsedAtUtc = _clock.UtcNow;
        await _nonceStore.MarkUsedAsync(DeviceChallengePurpose.Heartbeat.ToString(), request.Nonce, TimeSpan.FromMinutes(10), cancellationToken).ConfigureAwait(false);

        var suspicious = _options.RequireIntegrityCheck && string.IsNullOrWhiteSpace(request.ClientIntegrityHash);
        var response = _sessions.Issue(validation.Value, device, validation.Value.UserId, request.AppVersion, request.ClientIntegrityHash, suspicious);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result<LicenseSessionResponse>.Success(response);
    }

    private async Task<Result<License>> ValidateLicenseBindingAsync(Guid licenseId, Guid deviceId, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var license = await _db.Licenses.FirstOrDefaultAsync(x => x.Id == licenseId, cancellationToken).ConfigureAwait(false);
        if (license is null)
        {
            return Result<License>.Failure("LicenseNotFound", "License was not found.");
        }

        if (license.Status != LicenseStatus.Active || license.ExpiresAtUtc <= now)
        {
            license.Status = license.ExpiresAtUtc <= now ? LicenseStatus.Expired : license.Status;
            return Result<License>.Failure("LicenseInactive", "License is expired, revoked, or suspended.");
        }

        var active = await _db.LicenseActivations.AnyAsync(
            x => x.LicenseId == licenseId && x.DeviceId == deviceId && x.IsActive && x.DeactivatedAtUtc == null,
            cancellationToken).ConfigureAwait(false);
        if (!active)
        {
            return Result<License>.Failure("LicenseDeviceMismatch", "License is not activated for this device.");
        }

        return Result<License>.Success(license);
    }

    private async Task<DeviceChallenge?> GetUsableChallengeAsync(DeviceChallengePurpose purpose, Guid deviceId, string nonce, string ipHash, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        return await _db.DeviceChallenges.FirstOrDefaultAsync(
            x => x.Nonce == nonce
                 && x.Purpose == purpose
                 && x.DeviceId == deviceId
                 && x.UsedAtUtc == null
                 && x.ExpiresAtUtc > now
                 && x.IpHash == ipHash,
            cancellationToken).ConfigureAwait(false);
    }

    private bool IsTimestampAllowed(DateTimeOffset timestampUtc)
    {
        return Math.Abs((_clock.UtcNow - timestampUtc).TotalSeconds) <= _options.ClockSkewSeconds;
    }

    private bool IsClientVersionAllowed(string appVersion)
    {
        if (!Version.TryParse(_options.MinimumClientVersion, out var min) || !Version.TryParse(appVersion, out var current))
        {
            return true;
        }

        return current >= min;
    }

    private static string? TryReadTokenId(string token)
    {
        try
        {
            return new JwtSecurityTokenHandler().ReadJwtToken(token).Id;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
