using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Infrastructure.Audit;
using MacroLicense.Infrastructure.Clock;
using MacroLicense.Infrastructure.Crypto;
using MacroLicense.Infrastructure.Identity;
using MacroLicense.Infrastructure.Persistence;
using MacroLicense.Infrastructure.Redis;
using MacroLicense.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MacroLicense.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMacroLicenseInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LicenseSecurityOptions>(configuration.GetSection("LicenseSecurity"));
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.Configure<RedisOptions>(configuration.GetSection("Redis"));
        services.Configure<DatabaseOptions>(configuration.GetSection("Database"));

        var database = configuration.GetSection("Database").Get<DatabaseOptions>() ?? new DatabaseOptions();
        services.AddDbContext<AppDbContext>(options =>
        {
            if (database.Provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlServer(database.ConnectionString, sql => sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
            }
            else
            {
                options.UseNpgsql(database.ConnectionString, npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
            }
        });

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IServerSecretProvider, ServerSecretProvider>();
        services.AddSingleton<ICryptoRandomService, CryptoRandomService>();
        services.AddSingleton<ILicenseKeyGenerator, LicenseKeyGenerator>();
        services.AddSingleton<IIpHashService, HmacIpHasher>();
        services.AddSingleton<IDeviceSignatureVerifier, EcdsaSignatureVerifier>();
        services.AddSingleton<ISessionTokenSigner, JwtLicenseSessionSigner>();

        var redis = configuration.GetSection("Redis").Get<RedisOptions>() ?? new RedisOptions();
        if (redis.Enabled)
        {
            services.AddSingleton<INonceStore, RedisNonceStore>();
        }
        else
        {
            services.AddSingleton<INonceStore, InMemoryNonceStore>();
        }

        services.AddScoped<DeviceRegistry>();
        services.AddScoped<LicenseSessionIssuer>();
        services.AddScoped<IAuditLogService, AuditLogWriter>();
        services.AddScoped<IUserAccountService, UserAccountService>();
        services.AddScoped<IDeviceService, DeviceService>();
        services.AddScoped<ITrialService, TrialService>();
        services.AddScoped<IDeviceChallengeService, DeviceChallengeService>();
        services.AddScoped<ILicenseActivationService, LicenseActivationService>();
        services.AddScoped<ILicenseValidationService, LicenseValidationService>();
        services.AddScoped<ILicenseKeyAdminService, LicenseKeyAdminService>();
        services.AddScoped<IAdminLicenseService, AdminLicenseService>();

        return services;
    }
}
