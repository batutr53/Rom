namespace MacroLicense.Domain.Entities;

public sealed class LicenseActivation
{
    public Guid Id { get; set; }
    public Guid LicenseId { get; set; }
    public Guid DeviceId { get; set; }
    public DateTimeOffset ActivatedAtUtc { get; set; }
    public string IpHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? DeactivatedAtUtc { get; set; }
    public string? DeactivationReason { get; set; }

    public License? License { get; set; }
    public Device? Device { get; set; }
}
