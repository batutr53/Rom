using MacroLicense.Domain.Enums;

namespace MacroLicense.Domain.Entities;

public sealed class AdminGeneratedKeyBatch
{
    public Guid Id { get; set; }
    public LicensePlan Plan { get; set; }
    public int Count { get; set; }
    public Guid GeneratedByAdminId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string? Notes { get; set; }
}
