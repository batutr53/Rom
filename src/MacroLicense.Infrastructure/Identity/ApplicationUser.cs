using Microsoft.AspNetCore.Identity;

namespace MacroLicense.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAtUtc { get; set; }
    public bool IsBlocked { get; set; }
    public DateTimeOffset? LastLoginAtUtc { get; set; }
}
