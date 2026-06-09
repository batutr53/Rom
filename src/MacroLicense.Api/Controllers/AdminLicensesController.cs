using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MacroLicense.Api.Controllers;

[Authorize(Policy = "AdminOnly")]
[Route("api/admin")]
public sealed class AdminLicensesController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAdminLicenseService _licenses;
    private readonly IAuditLogService _audit;

    public AdminLicensesController(AppDbContext db, IAdminLicenseService licenses, IAuditLogService audit)
    {
        _db = db;
        _licenses = licenses;
        _audit = audit;
    }

    [HttpGet("licenses")]
    public async Task<IActionResult> Licenses(CancellationToken cancellationToken)
    {
        var licenses = await _db.Licenses
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(500)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var items = licenses.Select(ToAdminLicenseListItem).ToList();
        return Ok(items);
    }

    [HttpPost("licenses/{id:guid}/revoke")]
    public async Task<IActionResult> RevokeLicense(Guid id, RevokeLicenseRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _licenses.RevokeLicenseAsync(id, request.Reason, GetCurrentUserId() ?? Guid.Empty, cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("licenses/{id:guid}/extend")]
    public async Task<IActionResult> ExtendLicense(Guid id, ExtendLicenseRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _licenses.ExtendLicenseAsync(id, request, GetCurrentUserId() ?? Guid.Empty, cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("licenses/{id:guid}/reset-device")]
    public async Task<IActionResult> ResetDevice(Guid id, RevokeLicenseRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _licenses.ResetDeviceAsync(id, request.Reason, GetCurrentUserId() ?? Guid.Empty, cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("devices/{id:guid}/block")]
    public async Task<IActionResult> BlockDevice(Guid id, BlockDeviceRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _licenses.BlockDeviceAsync(id, request.Reason, GetCurrentUserId() ?? Guid.Empty, cancellationToken).ConfigureAwait(false));
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs(CancellationToken cancellationToken)
    {
        return Ok(await _audit.ListAsync(cancellationToken).ConfigureAwait(false));
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var users = await _db.Users
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(500)
            .Select(x => new AdminUserListItem(
                x.Id,
                x.Email ?? string.Empty,
                x.IsBlocked,
                x.CreatedAtUtc,
                x.LastLoginAtUtc,
                _db.Licenses.Count(license => license.UserId == x.Id && license.Status == MacroLicense.Domain.Enums.LicenseStatus.Active && license.ExpiresAtUtc > now),
                _db.Licenses
                    .Where(license => license.UserId == x.Id)
                    .OrderByDescending(license => license.ExpiresAtUtc)
                    .Select(license => (DateTimeOffset?)license.ExpiresAtUtc)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Ok(users);
    }

    [HttpGet("users/{id:guid}")]
    public async Task<IActionResult> UserDetail(Guid id, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var user = await _db.Users
            .Where(x => x.Id == id)
            .Select(x => new AdminUserListItem(
                x.Id,
                x.Email ?? string.Empty,
                x.IsBlocked,
                x.CreatedAtUtc,
                x.LastLoginAtUtc,
                _db.Licenses.Count(license => license.UserId == x.Id && license.Status == MacroLicense.Domain.Enums.LicenseStatus.Active && license.ExpiresAtUtc > now),
                _db.Licenses
                    .Where(license => license.UserId == x.Id)
                    .OrderByDescending(license => license.ExpiresAtUtc)
                    .Select(license => (DateTimeOffset?)license.ExpiresAtUtc)
                    .FirstOrDefault()))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return NotFound(new ApiErrorResponse("NotFound", "User was not found."));
        }

        var licenseEntities = await _db.Licenses
            .Where(x => x.UserId == id)
            .OrderByDescending(x => x.ExpiresAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var licenses = licenseEntities.Select(ToAdminLicenseListItem).ToList();

        var licenseIds = licenses.Select(x => x.Id).ToArray();
        var deviceIds = await _db.LicenseActivations
            .Where(x => licenseIds.Contains(x.LicenseId))
            .Select(x => x.DeviceId)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var devices = await _db.Devices
            .Where(x => deviceIds.Contains(x.Id))
            .OrderByDescending(x => x.LastSeenAtUtc)
            .Select(x => new AdminDeviceListItem(
                x.Id,
                x.DeviceName,
                x.OsVersion,
                x.AppVersion,
                x.DeviceFingerprintHash,
                x.IsBlocked,
                x.BlockReason,
                x.FirstSeenAtUtc,
                x.LastSeenAtUtc))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var auditEntities = await _db.AuditLogs
            .Where(x => x.UserId == id || licenseIds.Contains(x.LicenseId ?? Guid.Empty))
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var auditLogs = auditEntities
            .Select(x => new AuditLogListItem(
                x.Id,
                x.UserId,
                x.DeviceId,
                x.LicenseId,
                x.EventType,
                x.Severity.ToString(),
                x.Message,
                x.CreatedAtUtc))
            .ToList();

        return Ok(new AdminUserDetailResponse(user, licenses, devices, auditLogs));
    }

    [HttpGet("trial-claims")]
    public async Task<IActionResult> TrialClaims(CancellationToken cancellationToken)
    {
        var claims = await _db.TrialClaims
            .OrderByDescending(x => x.ClaimedAtUtc)
            .Take(500)
            .Select(x => new
            {
                x.Id,
                x.DeviceFingerprintHash,
                x.IpHash,
                x.LicenseId,
                x.UserId,
                x.DeviceId,
                x.ClaimedAtUtc,
                x.ExpiresAtUtc,
                x.AppVersion
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return Ok(claims);
    }

    private static AdminLicenseListItem ToAdminLicenseListItem(MacroLicense.Domain.Entities.License license)
    {
        return new AdminLicenseListItem(
            license.Id,
            license.UserId,
            Enum.Parse<MacroLicense.Contracts.SharedEnums.LicensePlan>(license.Plan.ToString()),
            license.LicenseType.ToString(),
            license.Status.ToString(),
            license.StartsAtUtc,
            license.ExpiresAtUtc,
            license.UnlimitedClientsUntilUtc,
            license.MaxDevices,
            license.CreatedAtUtc,
            license.RevokedAtUtc,
            license.RevokeReason);
    }
}
