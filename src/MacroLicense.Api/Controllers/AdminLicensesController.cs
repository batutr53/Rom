using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Infrastructure.Identity;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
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
    private readonly UserManager<ApplicationUser> _users;

    public AdminLicensesController(
        AppDbContext db,
        IAdminLicenseService licenses,
        IAuditLogService audit,
        UserManager<ApplicationUser> users)
    {
        _db = db;
        _licenses = licenses;
        _audit = audit;
        _users = users;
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

    [HttpPost("users/admins")]
    public async Task<IActionResult> CreateAdminUser(CreateAdminUserRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeAdminEmail(request.Email);
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ApiErrorResponse("Validation", "Email ve parola zorunlu."));
        }

        var role = string.Equals(request.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase)
            ? "SuperAdmin"
            : "Admin";
        var existing = await _users.FindByEmailAsync(email).ConfigureAwait(false);
        if (existing is not null)
        {
            return Conflict(new ApiErrorResponse("AlreadyExists", "Bu email ile kullanici zaten var."));
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            UserName = email,
            EmailConfirmed = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        var created = await _users.CreateAsync(user, request.Password).ConfigureAwait(false);
        if (!created.Succeeded)
        {
            return BadRequest(new ApiErrorResponse("Identity", FormatIdentityErrors(created)));
        }

        var roleResult = await _users.AddToRoleAsync(user, role).ConfigureAwait(false);
        if (!roleResult.Succeeded)
        {
            return BadRequest(new ApiErrorResponse("Identity", FormatIdentityErrors(roleResult)));
        }

        await WriteUserAdminAuditAsync(user.Id, "AdminUserCreated", "Info", $"{role} kullanicisi olusturuldu: {email}", cancellationToken).ConfigureAwait(false);
        return Ok(await BuildAdminUserListItemAsync(user.Id, cancellationToken).ConfigureAwait(false));
    }

    [HttpPut("users/{id:guid}/password")]
    public async Task<IActionResult> UpdateAdminUserPassword(Guid id, UpdateAdminUserPasswordRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ApiErrorResponse("Validation", "Yeni parola zorunlu."));
        }

        var user = await _users.FindByIdAsync(id.ToString()).ConfigureAwait(false);
        if (user is null)
        {
            return NotFound(new ApiErrorResponse("NotFound", "User was not found."));
        }

        var removed = string.IsNullOrWhiteSpace(user.PasswordHash)
            ? IdentityResult.Success
            : await _users.RemovePasswordAsync(user).ConfigureAwait(false);
        if (!removed.Succeeded)
        {
            return BadRequest(new ApiErrorResponse("Identity", FormatIdentityErrors(removed)));
        }

        var added = await _users.AddPasswordAsync(user, request.Password).ConfigureAwait(false);
        if (!added.Succeeded)
        {
            return BadRequest(new ApiErrorResponse("Identity", FormatIdentityErrors(added)));
        }

        await WriteUserAdminAuditAsync(user.Id, "AdminUserPasswordReset", "Warning", $"Kullanici parolasi resetlendi: {user.Email}", cancellationToken).ConfigureAwait(false);
        return Ok(await BuildAdminUserListItemAsync(user.Id, cancellationToken).ConfigureAwait(false));
    }

    [HttpPut("users/{id:guid}/block")]
    public async Task<IActionResult> SetAdminUserBlock(Guid id, SetAdminUserBlockRequest request, CancellationToken cancellationToken)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId == id && request.IsBlocked)
        {
            return BadRequest(new ApiErrorResponse("InvalidOperation", "Kendi hesabini bloklayamazsin."));
        }

        var user = await _users.FindByIdAsync(id.ToString()).ConfigureAwait(false);
        if (user is null)
        {
            return NotFound(new ApiErrorResponse("NotFound", "User was not found."));
        }

        user.IsBlocked = request.IsBlocked;
        var updated = await _users.UpdateAsync(user).ConfigureAwait(false);
        if (!updated.Succeeded)
        {
            return BadRequest(new ApiErrorResponse("Identity", FormatIdentityErrors(updated)));
        }

        var action = request.IsBlocked ? "bloklandi" : "aktif edildi";
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Not yok" : request.Reason.Trim();
        await WriteUserAdminAuditAsync(user.Id, request.IsBlocked ? "AdminUserBlocked" : "AdminUserUnblocked", request.IsBlocked ? "Warning" : "Info", $"Kullanici {action}: {user.Email}. {reason}", cancellationToken).ConfigureAwait(false);
        return Ok(await BuildAdminUserListItemAsync(user.Id, cancellationToken).ConfigureAwait(false));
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

    private async Task<AdminUserListItem> BuildAdminUserListItemAsync(Guid id, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return await _db.Users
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
            .FirstAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task WriteUserAdminAuditAsync(Guid userId, string eventType, string severity, string message, CancellationToken cancellationToken)
    {
        await _audit.WriteAsync(new AuditLogEntry(userId, null, null, eventType, severity, null, message, new
        {
            AdminUserId = GetCurrentUserId(),
            At = DateTimeOffset.UtcNow
        }), cancellationToken).ConfigureAwait(false);
    }

    private static string NormalizeAdminEmail(string value)
    {
        var clean = value.Trim();
        return clean.Contains('@', StringComparison.Ordinal)
            ? clean
            : $"{clean}@babemacro.local";
    }

    private static string FormatIdentityErrors(IdentityResult result)
    {
        return string.Join(" ", result.Errors.Select(error => string.IsNullOrWhiteSpace(error.Description) ? error.Code : error.Description));
    }
}
