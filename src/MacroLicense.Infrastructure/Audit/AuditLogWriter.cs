using System.Text.Json;
using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Domain.Entities;
using MacroLicense.Domain.Enums;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MacroLicense.Infrastructure.Audit;

public sealed class AuditLogWriter : IAuditLogService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public AuditLogWriter(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken)
    {
        var severity = Enum.TryParse<AuditSeverity>(entry.Severity, ignoreCase: true, out var parsed)
            ? parsed
            : AuditSeverity.Info;

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = entry.UserId,
            DeviceId = entry.DeviceId,
            LicenseId = entry.LicenseId,
            EventType = entry.EventType,
            Severity = severity,
            IpHash = entry.IpHash,
            Message = entry.Message,
            MetadataJson = entry.Metadata is null ? "{}" : JsonSerializer.Serialize(entry.Metadata),
            CreatedAtUtc = _clock.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AuditLogListItem>> ListAsync(CancellationToken cancellationToken)
    {
        return await _db.AuditLogs
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(500)
            .Select(x => new AuditLogListItem(x.Id, x.UserId, x.DeviceId, x.LicenseId, x.EventType, x.Severity.ToString(), x.Message, x.CreatedAtUtc))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
