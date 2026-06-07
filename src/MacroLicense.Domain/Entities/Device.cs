namespace MacroLicense.Domain.Entities;

public sealed class Device
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string DeviceFingerprintHash { get; set; } = string.Empty;
    public string DevicePublicKeyPem { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string OsVersion { get; set; } = string.Empty;
    public string AppVersion { get; set; } = string.Empty;
    public string FirstSeenIpHash { get; set; } = string.Empty;
    public string LastSeenIpHash { get; set; } = string.Empty;
    public DateTimeOffset FirstSeenAtUtc { get; set; }
    public DateTimeOffset LastSeenAtUtc { get; set; }
    public bool IsBlocked { get; set; }
    public string? BlockReason { get; set; }

    public ICollection<LicenseActivation> Activations { get; set; } = new List<LicenseActivation>();
    public ICollection<LicenseSession> Sessions { get; set; } = new List<LicenseSession>();
}
