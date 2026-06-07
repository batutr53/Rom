using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using MacroLicense.Application.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MacroLicense.Infrastructure.Crypto;

public sealed class JwtLicenseSessionSigner : ISessionTokenSigner
{
    private readonly IServerSecretProvider _secrets;
    private readonly JwtOptions _jwtOptions;

    public JwtLicenseSessionSigner(IServerSecretProvider secrets, IOptions<JwtOptions> jwtOptions)
    {
        _secrets = secrets;
        _jwtOptions = jwtOptions.Value;
    }

    public SignedLicenseSession Sign(LicenseSessionDescriptor descriptor)
    {
        var privatePem = _secrets.GetSessionSigningKeyPem();
        if (string.IsNullOrWhiteSpace(privatePem))
        {
            throw new InvalidOperationException("License session private signing key is missing.");
        }

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportFromPem(privatePem);

        var key = new ECDsaSecurityKey(ecdsa)
        {
            CryptoProviderFactory = new CryptoProviderFactory
            {
                CacheSignatureProviders = false
            }
        };
        var credentials = new SigningCredentials(key, SecurityAlgorithms.EcdsaSha256);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Jti, descriptor.SessionTokenId),
            new(JwtRegisteredClaimNames.Iat, descriptor.IssuedAtUtc.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new("licenseId", descriptor.LicenseId.ToString("D")),
            new("deviceId", descriptor.DeviceId.ToString("D")),
            new("plan", descriptor.Plan.ToString()),
            new("maxClients", descriptor.MaxClients?.ToString() ?? "unlimited"),
            new("unlimitedClients", descriptor.UnlimitedClients ? "true" : "false"),
            new("offlineGraceUntilUtc", descriptor.OfflineGraceUntilUtc.UtcDateTime.ToString("O"))
        };

        if (descriptor.UnlimitedClientsUntilUtc.HasValue)
        {
            claims.Add(new Claim("unlimitedClientsUntilUtc", descriptor.UnlimitedClientsUntilUtc.Value.UtcDateTime.ToString("O")));
        }

        if (descriptor.UserId.HasValue)
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Sub, descriptor.UserId.Value.ToString("D")));
        }

        claims.AddRange(descriptor.Features.Select(feature => new Claim("features", feature)));

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: descriptor.IssuedAtUtc.UtcDateTime,
            expires: descriptor.ExpiresAtUtc.UtcDateTime,
            signingCredentials: credentials);

        return new SignedLicenseSession(
            new JwtSecurityTokenHandler().WriteToken(token),
            descriptor.SessionTokenId,
            descriptor.ExpiresAtUtc,
            descriptor.OfflineGraceUntilUtc);
    }
}
