namespace MacroLicense.Domain.Entities;

public sealed class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public bool IsBlocked { get; set; }
    public DateTimeOffset? LastLoginAtUtc { get; set; }
}
