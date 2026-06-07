using System.Text;
using MacroLicense.Application.Security;
using Microsoft.Extensions.Options;

namespace MacroLicense.Infrastructure.Crypto;

public interface IServerSecretProvider
{
    byte[] GetPepper();
    string GetJwtSigningKey();
    string? GetSessionSigningKeyPem();
}

public sealed class ServerSecretProvider : IServerSecretProvider
{
    private readonly LicenseSecurityOptions _licenseOptions;
    private readonly JwtOptions _jwtOptions;

    public ServerSecretProvider(IOptions<LicenseSecurityOptions> licenseOptions, IOptions<JwtOptions> jwtOptions)
    {
        _licenseOptions = licenseOptions.Value;
        _jwtOptions = jwtOptions.Value;
    }

    public byte[] GetPepper()
    {
        var value = Environment.GetEnvironmentVariable(_licenseOptions.ServerPepperEnvName);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Required server pepper environment variable '{_licenseOptions.ServerPepperEnvName}' is missing.");
        }

        return Encoding.UTF8.GetBytes(value);
    }

    public string GetJwtSigningKey()
    {
        var value = Environment.GetEnvironmentVariable(_jwtOptions.SigningKeyEnvName);
        if (string.IsNullOrWhiteSpace(value) || value.Length < 32)
        {
            throw new InvalidOperationException($"Required JWT signing key environment variable '{_jwtOptions.SigningKeyEnvName}' is missing or too short.");
        }

        return value;
    }

    public string? GetSessionSigningKeyPem()
    {
        var fromEnv = Environment.GetEnvironmentVariable(_licenseOptions.SessionSigningKeyEnvName);
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            return fromEnv;
        }

        if (File.Exists(_licenseOptions.SessionSigningKeyFile))
        {
            return File.ReadAllText(_licenseOptions.SessionSigningKeyFile);
        }

        return null;
    }
}
