namespace MacroLicense.Domain.Entities;

public sealed class IpBlockList
{
    public Guid Id { get; set; }
    public string IpHash { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? ExpiresAtUtc { get; set; }
}
