using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Common;
using MacroLicense.Application.Services;
using MacroLicense.Domain.Enums;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MacroLicense.Infrastructure.Services;

public sealed class AdminLicenseService : IAdminLicenseService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly IAuditLogService _audit;

    public AdminLicenseService(AppDbContext db, IClock clock, IAuditLogService audit)
    {
        _db = db;
        _clock = clock;
        _audit = audit;
    }

    public async Task<Result> RevokeLicenseAsync(Guid id, string reason, Guid adminUserId, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(x => x.Id == id, cancellationToken).ConfigureAwait(false);
        if (license is null)
        {
            return Result.Failure("NotFound", "License was not found.");
        }

        license.Status = LicenseStatus.Revoked;
        license.RevokedAtUtc = _clock.UtcNow;
        license.RevokeReason = reason;

        var sessions = await _db.LicenseSessions.Where(x => x.LicenseId == id && x.RevokedAtUtc == null).ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var session in sessions)
        {
            session.RevokedAtUtc = _clock.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _audit.WriteAsync(new AuditLogEntry(adminUserId, null, id, "LicenseRevoked", "Critical", null, "Admin revoked a license.", new { reason }), cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> ResetDeviceAsync(Guid id, string reason, Guid adminUserId, CancellationToken cancellationToken)
    {
        var activations = await _db.LicenseActivations.Where(x => x.LicenseId == id && x.IsActive).ToListAsync(cancellationToken).ConfigureAwait(false);
        if (activations.Count == 0)
        {
            return Result.Failure("NotFound", "No active device binding was found for this license.");
        }

        foreach (var activation in activations)
        {
            activation.IsActive = false;
            activation.DeactivatedAtUtc = _clock.UtcNow;
            activation.DeactivationReason = reason;
        }

        var sessions = await _db.LicenseSessions.Where(x => x.LicenseId == id && x.RevokedAtUtc == null).ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var session in sessions)
        {
            session.RevokedAtUtc = _clock.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _audit.WriteAsync(new AuditLogEntry(adminUserId, null, id, "LicenseDeviceReset", "Warning", null, "Admin reset license device binding.", new { reason }), cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> BlockDeviceAsync(Guid deviceId, string reason, Guid adminUserId, CancellationToken cancellationToken)
    {
        var device = await _db.Devices.FirstOrDefaultAsync(x => x.Id == deviceId, cancellationToken).ConfigureAwait(false);
        if (device is null)
        {
            return Result.Failure("NotFound", "Device was not found.");
        }

        device.IsBlocked = true;
        device.BlockReason = reason;
        var sessions = await _db.LicenseSessions.Where(x => x.DeviceId == deviceId && x.RevokedAtUtc == null).ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var session in sessions)
        {
            session.RevokedAtUtc = _clock.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _audit.WriteAsync(new AuditLogEntry(adminUserId, deviceId, null, "DeviceBlocked", "Critical", null, "Admin blocked device.", new { reason }), cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
