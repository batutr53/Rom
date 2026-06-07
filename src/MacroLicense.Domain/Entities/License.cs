using MacroLicense.Domain.Enums;

namespace MacroLicense.Domain.Entities;

public sealed class License
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public LicenseType LicenseType { get; set; }
    public LicensePlan Plan { get; set; }
    public LicenseStatus Status { get; set; } = LicenseStatus.Active;
    public DateTimeOffset StartsAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? UnlimitedClientsUntilUtc { get; set; }
    public int MaxDevices { get; set; } = 1;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
    public string? RevokeReason { get; set; }

    public ICollection<LicenseActivation> Activations { get; set; } = new List<LicenseActivation>();
    public ICollection<LicenseSession> Sessions { get; set; } = new List<LicenseSession>();
}
