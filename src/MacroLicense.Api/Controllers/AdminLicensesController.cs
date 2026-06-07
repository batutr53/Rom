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
        var items = await _db.Licenses
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(500)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                x.LicenseType,
                x.Plan,
                x.Status,
                x.StartsAtUtc,
                x.ExpiresAtUtc,
                x.UnlimitedClientsUntilUtc,
                x.MaxDevices
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return Ok(items);
    }

    [HttpPost("licenses/{id:guid}/revoke")]
    public async Task<IActionResult> RevokeLicense(Guid id, RevokeLicenseRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _licenses.RevokeLicenseAsync(id, request.Reason, GetCurrentUserId() ?? Guid.Empty, cancellationToken).ConfigureAwait(false));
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
}
