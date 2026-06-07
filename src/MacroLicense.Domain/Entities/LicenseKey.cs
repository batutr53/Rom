using MacroLicense.Domain.Enums;

namespace MacroLicense.Domain.Entities;

public sealed class LicenseKey
{
    public Guid Id { get; set; }
    public string KeyId { get; set; } = string.Empty;
    public string SecretHash { get; set; } = string.Empty;
    public LicensePlan Plan { get; set; }
    public LicenseKeyStatus Status { get; set; } = LicenseKeyStatus.Generated;
    public Guid GeneratedByAdminId { get; set; }
    public DateTimeOffset GeneratedAtUtc { get; set; }
    public DateTimeOffset? ActivatedAtUtc { get; set; }
    public Guid? ActivatedByUserId { get; set; }
    public Guid? ActivatedLicenseId { get; set; }
    public string? Notes { get; set; }
    public Guid? BatchId { get; set; }
}
