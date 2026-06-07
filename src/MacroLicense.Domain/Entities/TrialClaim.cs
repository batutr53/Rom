namespace MacroLicense.Domain.Entities;

public sealed class TrialClaim
{
    public Guid Id { get; set; }
    public string DeviceFingerprintHash { get; set; } = string.Empty;
    public string IpHash { get; set; } = string.Empty;
    public Guid LicenseId { get; set; }
    public DateTimeOffset ClaimedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public Guid? UserId { get; set; }
    public Guid DeviceId { get; set; }
    public string AppVersion { get; set; } = string.Empty;
    public string? UserAgent { get; set; }

    public License? License { get; set; }
    public Device? Device { get; set; }
}
