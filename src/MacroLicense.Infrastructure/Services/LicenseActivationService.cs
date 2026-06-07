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

public sealed class LicenseActivationService : ILicenseActivationService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly ILicenseKeyGenerator _keyGenerator;
    private readonly IDeviceSignatureVerifier _signatureVerifier;
    private readonly INonceStore _nonceStore;
    private readonly DeviceRegistry _devices;
    private readonly LicenseSessionIssuer _sessions;
    private readonly IAuditLogService _audit;
    private readonly LicenseSecurityOptions _options;

    public LicenseActivationService(
        AppDbContext db,
        IClock clock,
        ILicenseKeyGenerator keyGenerator,
        IDeviceSignatureVerifier signatureVerifier,
        INonceStore nonceStore,
        DeviceRegistry devices,
        LicenseSessionIssuer sessions,
        IAuditLogService audit,
        IOptions<LicenseSecurityOptions> options)
    {
        _db = db;
        _clock = clock;
        _keyGenerator = keyGenerator;
        _signatureVerifier = signatureVerifier;
        _nonceStore = nonceStore;
        _devices = devices;
        _sessions = sessions;
        _audit = audit;
        _options = options.Value;
    }

    public async Task<Result<LicenseSessionResponse>> ActivateAsync(ActivateLicenseRequest request, RequestContext context, Guid? userId, CancellationToken cancellationToken)
    {
        var parsed = _keyGenerator.TryParse(request.LicenseKey);
        if (parsed is null)
        {
            await _audit.WriteAsync(new AuditLogEntry(userId, null, null, "InvalidLicenseKeyFormat", "Warning", context.IpHash, "Activation rejected due to invalid key format/checksum.", null), cancellationToken).ConfigureAwait(false);
            return Result<LicenseSessionResponse>.Failure("InvalidLicenseKey", "License key format is invalid.");
        }

        var challenge = await GetUsableChallengeAsync(DeviceChallengePurpose.ActivateLicense, null, request.ChallengeNonce, context.IpHash, cancellationToken).ConfigureAwait(false);
        if (challenge is null)
        {
            return Result<LicenseSessionResponse>.Failure("ChallengeInvalid", "Activation challenge is invalid or expired.");
        }

        var payload = DeviceSignaturePayloads.ForLicenseActivation(request.LicenseKey, request.DeviceFingerprintHash, request.AppVersion, request.ChallengeNonce);
        if (!_signatureVerifier.VerifyPemSignature(request.DevicePublicKeyPem, payload, request.Signature))
        {
            await _audit.WriteAsync(new AuditLogEntry(userId, null, null, "InvalidActivationSignature", "Warning", context.IpHash, "Activation rejected due to invalid device signature.", new { parsed.KeyId }), cancellationToken).ConfigureAwait(false);
            return Result<LicenseSessionResponse>.Failure("SignatureInvalid", "Device signature is invalid.");
        }

        var key = await _db.LicenseKeys.FirstOrDefaultAsync(x => x.KeyId == parsed.KeyId, cancellationToken).ConfigureAwait(false);
        if (key is null || !_keyGenerator.VerifySecret(key.SecretHash, parsed.Secret))
        {
            await _audit.WriteAsync(new AuditLogEntry(userId, null, null, "LicenseKeySecretMismatch", "Warning", context.IpHash, "Activation rejected due to unknown key or secret mismatch.", new { parsed.KeyId }), cancellationToken).ConfigureAwait(false);
            return Result<LicenseSessionResponse>.Failure("InvalidLicenseKey", "License key is invalid.");
        }

        if (key.Status != LicenseKeyStatus.Generated)
        {
            return Result<LicenseSessionResponse>.Failure("LicenseKeyAlreadyUsed", "License key is not available for activation.");
        }

        var (device, _) = await _devices.GetOrCreateAsync(
            request.DeviceFingerprintHash,
            request.DevicePublicKeyPem,
            request.DeviceName,
            request.OsVersion,
            request.AppVersion,
            context.IpHash,
            userId,
            cancellationToken).ConfigureAwait(false);

        if (device.IsBlocked)
        {
            return Result<LicenseSessionResponse>.Failure("DeviceBlocked", "This device is blocked.");
        }

        var now = _clock.UtcNow;
        var activeActivation = await _db.LicenseActivations
            .Include(x => x.License)
            .Where(x => x.DeviceId == device.Id
                        && x.IsActive
                        && x.License != null
                        && x.License.Status == LicenseStatus.Active
                        && x.License.ExpiresAtUtc > now)
            .OrderByDescending(x => x.License!.ExpiresAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var license = activeActivation?.License;
        var extensionStart = license is null ? now : (license.ExpiresAtUtc > now ? license.ExpiresAtUtc : now);
        var extendedExpiresAt = extensionStart.AddDays((int)key.Plan);
        var unlimitedClientsUntil = key.Plan == LicensePlan.Paid30Days
            ? extendedExpiresAt
            : license?.UnlimitedClientsUntilUtc;

        if (license is null)
        {
            license = new License
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                LicenseType = LicenseType.Paid,
                Plan = key.Plan,
                Status = LicenseStatus.Active,
                StartsAtUtc = now,
                ExpiresAtUtc = extendedExpiresAt,
                UnlimitedClientsUntilUtc = unlimitedClientsUntil,
                MaxDevices = _options.MaxDevicesPerPaidLicense,
                CreatedAtUtc = now
            };

            _db.Licenses.Add(license);
            _db.LicenseActivations.Add(new LicenseActivation
            {
                Id = Guid.NewGuid(),
                LicenseId = license.Id,
                DeviceId = device.Id,
                ActivatedAtUtc = now,
                IpHash = context.IpHash,
                IsActive = true
            });
        }
        else
        {
            license.UserId ??= userId;
            license.LicenseType = LicenseType.Paid;
            license.Plan = key.Plan;
            license.ExpiresAtUtc = extendedExpiresAt;
            license.UnlimitedClientsUntilUtc = unlimitedClientsUntil;
            license.MaxDevices = Math.Max(license.MaxDevices, _options.MaxDevicesPerPaidLicense);
        }

        key.Status = LicenseKeyStatus.Activated;
        key.ActivatedAtUtc = now;
        key.ActivatedByUserId = userId;
        key.ActivatedLicenseId = license.Id;
        challenge.UsedAtUtc = now;
        await _nonceStore.MarkUsedAsync(DeviceChallengePurpose.ActivateLicense.ToString(), request.ChallengeNonce, TimeSpan.FromMinutes(10), cancellationToken).ConfigureAwait(false);

        var response = _sessions.Issue(license, device, userId, request.AppVersion, null, suspicious: false);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _audit.WriteAsync(new AuditLogEntry(userId, device.Id, license.Id, "PaidLicenseActivated", "Info", context.IpHash, "Paid license key activated or extended.", new { key.KeyId, key.Plan, extensionStart, extendedExpiresAt }), cancellationToken).ConfigureAwait(false);
        return Result<LicenseSessionResponse>.Success(response);
    }

    public async Task<Result<LicenseSessionResponse>> ResumeAsync(ResumeLicenseRequest request, RequestContext context, Guid userId, CancellationToken cancellationToken)
    {
        var (device, _) = await _devices.GetOrCreateAsync(
            request.DeviceFingerprintHash,
            request.DevicePublicKeyPem,
            request.DeviceName,
            request.OsVersion,
            request.AppVersion,
            context.IpHash,
            userId,
            cancellationToken).ConfigureAwait(false);

        if (device.IsBlocked)
        {
            return Result<LicenseSessionResponse>.Failure("DeviceBlocked", "This device is blocked.");
        }

        var now = _clock.UtcNow;
        var license = await _db.Licenses
            .Include(x => x.Activations)
            .Where(x => x.Status == LicenseStatus.Active
                        && x.ExpiresAtUtc > now
                        && (x.UserId == userId || x.Activations.Any(a => a.DeviceId == device.Id && a.IsActive)))
            .OrderByDescending(x => x.ExpiresAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (license is null)
        {
            return Result<LicenseSessionResponse>.Failure("LicenseNotFound", "No active license was found for this account or device.");
        }

        license.UserId ??= userId;
        if (!license.Activations.Any(x => x.DeviceId == device.Id && x.IsActive))
        {
            if (license.Activations.Count(x => x.IsActive) >= license.MaxDevices)
            {
                return Result<LicenseSessionResponse>.Failure("LicenseDeviceLimit", "This license has reached its device limit.");
            }

            _db.LicenseActivations.Add(new LicenseActivation
            {
                Id = Guid.NewGuid(),
                LicenseId = license.Id,
                DeviceId = device.Id,
                ActivatedAtUtc = now,
                IpHash = context.IpHash,
                IsActive = true
            });
        }

        var response = _sessions.Issue(license, device, userId, request.AppVersion, null, suspicious: false);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _audit.WriteAsync(new AuditLogEntry(userId, device.Id, license.Id, "LicenseSessionResumed", "Info", context.IpHash, "User resumed an active license session.", null), cancellationToken).ConfigureAwait(false);
        return Result<LicenseSessionResponse>.Success(response);
    }

    private async Task<DeviceChallenge?> GetUsableChallengeAsync(DeviceChallengePurpose purpose, Guid? deviceId, string nonce, string ipHash, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        return await _db.DeviceChallenges.FirstOrDefaultAsync(
            x => x.Nonce == nonce
                 && x.Purpose == purpose
                 && x.UsedAtUtc == null
                 && x.ExpiresAtUtc > now
                 && (x.DeviceId == null || deviceId == null || x.DeviceId == deviceId)
                 && x.IpHash == ipHash,
            cancellationToken).ConfigureAwait(false);
    }
}
