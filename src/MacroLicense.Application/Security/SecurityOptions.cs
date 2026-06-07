namespace MacroLicense.Application.Security;

public sealed class LicenseSecurityOptions
{
    public string ServerPepperEnvName { get; set; } = "MACRO_LICENSE_PEPPER";
    public int SessionTokenMinutes { get; set; } = 10;
    public int OfflineGraceMinutes { get; set; } = 30;
    public int ClockSkewSeconds { get; set; } = 120;
    public int TrialDays { get; set; } = 3;
    public int MaxDevicesPerPaidLicense { get; set; } = 1;
    public bool RequireIntegrityCheck { get; set; } = true;
    public string MinimumClientVersion { get; set; } = "1.0.0";
    public string SessionSigningKeyEnvName { get; set; } = "MACRO_LICENSE_SESSION_SIGNING_KEY";
    public string SessionSigningKeyFile { get; set; } = "license-session-signing-key.pem";
}

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "MacroLicense.Api";
    public string Audience { get; set; } = "MacroApp.Desktop";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;
    public string SigningKeyEnvName { get; set; } = "MACRO_LICENSE_JWT_SIGNING_KEY";
}

public sealed class RedisOptions
{
    public string ConnectionString { get; set; } = "localhost:6379";
    public bool Enabled { get; set; } = true;
}

public sealed class DatabaseOptions
{
    public string Provider { get; set; } = "PostgreSql";
    public string ConnectionString { get; set; } = "Host=localhost;Port=5432;Database=macro_license;Username=macro;Password=macro_password";
}
