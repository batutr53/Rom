using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Common;
using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Domain.Entities;
using MacroLicense.Domain.Enums;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MacroLicense.Infrastructure.Services;

public sealed class LicenseKeyAdminService : ILicenseKeyAdminService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly ILicenseKeyGenerator _generator;
    private readonly IAuditLogService _audit;

    public LicenseKeyAdminService(AppDbContext db, IClock clock, ILicenseKeyGenerator generator, IAuditLogService audit)
    {
        _db = db;
        _clock = clock;
        _generator = generator;
        _audit = audit;
    }

    public async Task<Result<GenerateLicenseKeysResponse>> GenerateAsync(GenerateLicenseKeysRequest request, Guid adminUserId, CancellationToken cancellationToken)
    {
        var plan = LicenseMappings.ToDomain(request.Plan);
        if (plan is not (LicensePlan.Paid7Days or LicensePlan.Paid15Days or LicensePlan.Paid30Days))
        {
            return Result<GenerateLicenseKeysResponse>.Failure("InvalidPlan", "Only paid plans can be generated.");
        }

        var batch = new AdminGeneratedKeyBatch
        {
            Id = Guid.NewGuid(),
            Plan = plan,
            Count = request.Count,
            GeneratedByAdminId = adminUserId,
            CreatedAtUtc = _clock.UtcNow,
            Notes = request.Notes
        };

        _db.AdminGeneratedKeyBatches.Add(batch);
        var plaintextKeys = new List<string>(request.Count);
        for (var i = 0; i < request.Count; i++)
        {
            var generated = _generator.Generate(plan);
            plaintextKeys.Add(generated.PlainTextKey);
            _db.LicenseKeys.Add(new LicenseKey
            {
                Id = Guid.NewGuid(),
                KeyId = generated.KeyId,
                SecretHash = generated.SecretHash,
                Plan = plan,
                Status = LicenseKeyStatus.Generated,
                GeneratedByAdminId = adminUserId,
                GeneratedAtUtc = _clock.UtcNow,
                Notes = request.Notes,
                BatchId = batch.Id
            });
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _audit.WriteAsync(new AuditLogEntry(adminUserId, null, null, "LicenseKeysGenerated", "Info", null, "Admin generated paid license keys.", new { request.Plan, request.Count, batch.Id }), cancellationToken).ConfigureAwait(false);
        return Result<GenerateLicenseKeysResponse>.Success(new GenerateLicenseKeysResponse(batch.Id, plaintextKeys));
    }

    public async Task<IReadOnlyList<LicenseKeyListItem>> ListAsync(CancellationToken cancellationToken)
    {
        return await _db.LicenseKeys
            .OrderByDescending(x => x.GeneratedAtUtc)
            .Take(500)
            .Select(x => new LicenseKeyListItem(
                x.Id,
                x.KeyId,
                LicenseMappings.ToContract(x.Plan),
                LicenseMappings.ToContract(x.Status),
                x.GeneratedAtUtc,
                x.ActivatedAtUtc,
                x.ActivatedByUserId,
                x.ActivatedLicenseId,
                x.Notes,
                x.BatchId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Result> RevokeKeyAsync(Guid id, string reason, Guid adminUserId, CancellationToken cancellationToken)
    {
        var key = await _db.LicenseKeys.FirstOrDefaultAsync(x => x.Id == id, cancellationToken).ConfigureAwait(false);
        if (key is null)
        {
            return Result.Failure("NotFound", "License key was not found.");
        }

        key.Status = LicenseKeyStatus.Revoked;
        key.Notes = string.IsNullOrWhiteSpace(key.Notes) ? reason : $"{key.Notes}; revoked: {reason}";
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _audit.WriteAsync(new AuditLogEntry(adminUserId, null, key.ActivatedLicenseId, "LicenseKeyRevoked", "Warning", null, "Admin revoked a license key.", new { key.Id, key.KeyId, reason }), cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
