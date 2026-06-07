namespace MacroLicense.Domain.Entities;

public sealed class LicenseSession
{
    public Guid Id { get; set; }
    public Guid LicenseId { get; set; }
    public Guid DeviceId { get; set; }
    public Guid? UserId { get; set; }
    public string SessionTokenId { get; set; } = string.Empty;
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset OfflineGraceUntilUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
    public DateTimeOffset LastHeartbeatAtUtc { get; set; }
    public string ClientAppVersion { get; set; } = string.Empty;
    public string? ClientIntegrityHash { get; set; }
    public bool IsSuspicious { get; set; }

    public License? License { get; set; }
    public Device? Device { get; set; }
}
