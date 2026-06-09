using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MacroLicense.Infrastructure.Identity;

public static class IdentitySeed
{
    public static async Task SeedRolesAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in new[] { "SuperAdmin", "Admin", "Customer" })
        {
            if (!await roleManager.RoleExistsAsync(role).ConfigureAwait(false))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role)).ConfigureAwait(false);
            }
        }
    }

    public static async Task SeedBootstrapAdminAsync(IServiceProvider services)
    {
        var email = Environment.GetEnvironmentVariable("MACRO_LICENSE_BOOTSTRAP_ADMIN_EMAIL");
        var password = Environment.GetEnvironmentVariable("MACRO_LICENSE_BOOTSTRAP_ADMIN_PASSWORD");
        var shouldResetPassword = string.Equals(
            Environment.GetEnvironmentVariable("MACRO_LICENSE_BOOTSTRAP_ADMIN_RESET_PASSWORD"),
            "true",
            StringComparison.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeed");

        var normalizedEmail = email.Trim();
        var user = await users.FindByEmailAsync(normalizedEmail).ConfigureAwait(false);
        if (user is null)
        {
            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                Email = normalizedEmail,
                UserName = normalizedEmail,
                EmailConfirmed = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            var created = await users.CreateAsync(user, password).ConfigureAwait(false);
            if (!created.Succeeded)
            {
                logger.LogWarning("Bootstrap admin user could not be created: {Errors}", string.Join(", ", created.Errors.Select(x => x.Code)));
                return;
            }
        }
        else if (shouldResetPassword && !await users.CheckPasswordAsync(user, password).ConfigureAwait(false))
        {
            var removed = string.IsNullOrWhiteSpace(user.PasswordHash)
                ? IdentityResult.Success
                : await users.RemovePasswordAsync(user).ConfigureAwait(false);
            if (!removed.Succeeded)
            {
                logger.LogWarning("Bootstrap admin password could not be removed: {Errors}", string.Join(", ", removed.Errors.Select(x => x.Code)));
            }
            else
            {
                var added = await users.AddPasswordAsync(user, password).ConfigureAwait(false);
                if (!added.Succeeded)
                {
                    logger.LogWarning("Bootstrap admin password could not be reset: {Errors}", string.Join(", ", added.Errors.Select(x => x.Code)));
                }
            }
        }

        if (!await users.IsInRoleAsync(user, "SuperAdmin").ConfigureAwait(false))
        {
            await users.AddToRoleAsync(user, "SuperAdmin").ConfigureAwait(false);
        }
    }
}
