using MacroLicense.Domain.Enums;

namespace MacroLicense.Domain.Entities;

public sealed class DeviceChallenge
{
    public Guid Id { get; set; }
    public Guid? DeviceId { get; set; }
    public string Nonce { get; set; } = string.Empty;
    public DeviceChallengePurpose Purpose { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? UsedAtUtc { get; set; }
    public string IpHash { get; set; } = string.Empty;

    public Device? Device { get; set; }
}
