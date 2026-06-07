using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Common;
using MacroLicense.Application.DTOs;
using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Domain.Entities;
using MacroLicense.Domain.Enums;
using MacroLicense.Infrastructure.Identity;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MacroLicense.Infrastructure.Services;

public sealed class TrialService : ITrialService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly LicenseSecurityOptions _options;
    private readonly DeviceRegistry _devices;
    private readonly LicenseSessionIssuer _sessions;
    private readonly IAuditLogService _audit;
    private readonly UserManager<ApplicationUser>? _users;

    public TrialService(
        AppDbContext db,
        IClock clock,
        IOptions<LicenseSecurityOptions> options,
        DeviceRegistry devices,
        LicenseSessionIssuer sessions,
        IAuditLogService audit,
        UserManager<ApplicationUser>? users = null)
    {
        _db = db;
        _clock = clock;
        _options = options.Value;
        _devices = devices;
        _sessions = sessions;
        _audit = audit;
        _users = users;
    }

    public async Task<Result<LicenseSessionResponse>> StartTrialAsync(StartTrialRequest request, RequestContext context, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        Guid? userId;
        try
        {
            userId = await ResolveTrialUserAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException ex)
        {
            return Result<LicenseSessionResponse>.Failure("InvalidCredentials", ex.Message);
        }
        var blocked = await _db.IpBlockList.AnyAsync(x => x.IpHash == context.IpHash && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now), cancellationToken).ConfigureAwait(false);
        if (blocked)
        {
            return Result<LicenseSessionResponse>.Failure("IpBlocked", "This network is temporarily blocked.");
        }

        var existingClaim = await _db.TrialClaims
            .Include(x => x.License)
            .Include(x => x.Device)
            .Where(x => x.IpHash == context.IpHash || x.DeviceFingerprintHash == request.DeviceFingerprintHash)
            .OrderByDescending(x => x.ClaimedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var alreadyClaimed = existingClaim is not null;

        var canResumeExistingTrial =
            userId.HasValue &&
            existingClaim is not null &&
            existingClaim.License is not null &&
            existingClaim.DeviceFingerprintHash == request.DeviceFingerprintHash &&
            (existingClaim.UserId is null || existingClaim.UserId == userId.Value) &&
            (existingClaim.License.UserId is null || existingClaim.License.UserId == userId.Value);

        if (alreadyClaimed && canResumeExistingTrial && existingClaim?.License is { Status: LicenseStatus.Active } existingLicense && existingLicense.ExpiresAtUtc > now)
        {
            var (existingDevice, _) = await _devices.GetOrCreateAsync(
                request.DeviceFingerprintHash,
                request.DevicePublicKeyPem,
                request.DeviceName,
                request.OsVersion,
                request.AppVersion,
                context.IpHash,
                userId,
                cancellationToken).ConfigureAwait(false);

            existingClaim.UserId ??= userId;
            existingClaim.DeviceId = existingDevice.Id;
            existingLicense.UserId ??= userId;
            existingDevice.UserId ??= userId;

            var hasActivation = await _db.LicenseActivations.AnyAsync(
                x => x.LicenseId == existingLicense.Id && x.DeviceId == existingDevice.Id && x.IsActive,
                cancellationToken).ConfigureAwait(false);
            if (!hasActivation)
            {
                _db.LicenseActivations.Add(new LicenseActivation
                {
                    Id = Guid.NewGuid(),
                    LicenseId = existingLicense.Id,
                    DeviceId = existingDevice.Id,
                    ActivatedAtUtc = now,
                    IpHash = context.IpHash,
                    IsActive = true
                });
            }

            var existingResponse = _sessions.Issue(existingLicense, existingDevice, userId, request.AppVersion, null, suspicious: false);
            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await _audit.WriteAsync(new AuditLogEntry(userId, existingDevice.Id, existingLicense.Id, "TrialResumed", "Info", context.IpHash, "Existing trial session resumed.", null), cancellationToken).ConfigureAwait(false);
            return Result<LicenseSessionResponse>.Success(existingResponse);
        }

        alreadyClaimed = await _db.TrialClaims.AnyAsync(
            x => x.IpHash == context.IpHash || x.DeviceFingerprintHash == request.DeviceFingerprintHash,
            cancellationToken).ConfigureAwait(false);

        if (alreadyClaimed)
        {
            await _audit.WriteAsync(new AuditLogEntry(userId, null, null, "TrialAlreadyUsed", "Warning", context.IpHash, "Trial rejected because IP or device already claimed.", new { request.AppVersion }), cancellationToken).ConfigureAwait(false);
            return Result<LicenseSessionResponse>.Failure("TrialAlreadyUsed", "Free trial was already used for this device or public IP.");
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

        var license = new License
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            LicenseType = LicenseType.FreeTrial,
            Plan = LicensePlan.Free3Days,
            Status = LicenseStatus.Active,
            StartsAtUtc = now,
            ExpiresAtUtc = now.AddDays(_options.TrialDays),
            MaxDevices = 1,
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
        _db.TrialClaims.Add(new TrialClaim
        {
            Id = Guid.NewGuid(),
            DeviceFingerprintHash = request.DeviceFingerprintHash,
            IpHash = context.IpHash,
            LicenseId = license.Id,
            ClaimedAtUtc = now,
            ExpiresAtUtc = license.ExpiresAtUtc,
            UserId = userId,
            DeviceId = device.Id,
            AppVersion = request.AppVersion,
            UserAgent = context.UserAgent
        });

        var response = _sessions.Issue(license, device, userId, request.AppVersion, null, suspicious: false);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _audit.WriteAsync(new AuditLogEntry(userId, device.Id, license.Id, "TrialStarted", "Info", context.IpHash, "Trial license issued.", null), cancellationToken).ConfigureAwait(false);
        return Result<LicenseSessionResponse>.Success(response);
    }

    private async Task<Guid?> ResolveTrialUserAsync(StartTrialRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        if (_users is null)
        {
            throw new InvalidOperationException("User account service is not available.");
        }

        var email = request.Email.Trim();
        var existing = await _users.FindByEmailAsync(email).ConfigureAwait(false);
        if (existing is not null)
        {
            if (existing.IsBlocked || !await _users.CheckPasswordAsync(existing, request.Password).ConfigureAwait(false))
            {
                throw new InvalidOperationException("Email zaten kayitli. Deneme icin mevcut parolayi gir veya Giris Yap kullan.");
            }

            existing.LastLoginAtUtc = _clock.UtcNow;
            await _users.UpdateAsync(existing).ConfigureAwait(false);
            return existing.Id;
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            CreatedAtUtc = _clock.UtcNow
        };

        var created = await _users.CreateAsync(user, request.Password).ConfigureAwait(false);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", created.Errors.Select(x => x.Description)));
        }

        await _users.AddToRoleAsync(user, "Customer").ConfigureAwait(false);
        return user.Id;
    }
}
