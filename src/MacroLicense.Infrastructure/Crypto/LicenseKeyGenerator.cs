using System.Security.Cryptography;
using System.Text;
using MacroLicense.Application.Security;
using MacroLicense.Domain.Enums;
using MacroLicense.Domain.ValueObjects;

namespace MacroLicense.Infrastructure.Crypto;

public sealed class LicenseKeyGenerator : ILicenseKeyGenerator
{
    private readonly ICryptoRandomService _random;
    private readonly IServerSecretProvider _secrets;

    public LicenseKeyGenerator(ICryptoRandomService random, IServerSecretProvider secrets)
    {
        _random = random;
        _secrets = secrets;
    }

    public GeneratedLicenseKey Generate(LicensePlan plan)
    {
        if (plan is not (LicensePlan.Paid7Days or LicensePlan.Paid15Days or LicensePlan.Paid30Days))
        {
            throw new ArgumentOutOfRangeException(nameof(plan), "Only paid plans can generate license keys.");
        }

        var keyId = Base32Crockford.Encode(_random.GetBytes(9));
        var secret = Base32Crockford.Encode(_random.GetBytes(24));
        var checksum = CreateChecksum(keyId, secret);
        var plain = $"BMK-{keyId}-{secret}-{checksum}";

        return new GeneratedLicenseKey(plain, keyId, HashSecret(secret), checksum, plan);
    }

    public ParsedLicenseKey? TryParse(string plainTextKey)
    {
        if (string.IsNullOrWhiteSpace(plainTextKey))
        {
            return null;
        }

        var normalized = plainTextKey.Trim().ToUpperInvariant();
        var parts = normalized.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 4 || parts[0] != "BMK")
        {
            return null;
        }

        var keyId = Base32Crockford.Normalize(parts[1]);
        var secret = Base32Crockford.Normalize(parts[2]);
        var checksum = Base32Crockford.Normalize(parts[3]);
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(CreateChecksum(keyId, secret)),
                Encoding.ASCII.GetBytes(checksum)))
        {
            return null;
        }

        return new ParsedLicenseKey(keyId, secret, checksum, $"BMK-{keyId}-{secret}-{checksum}");
    }

    public string HashSecret(string normalizedSecret)
    {
        using var hmac = new HMACSHA256(_secrets.GetPepper());
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(Base32Crockford.Normalize(normalizedSecret)));
        return Convert.ToHexString(hash);
    }

    public bool VerifySecret(string expectedSecretHash, string normalizedSecret)
    {
        if (string.IsNullOrWhiteSpace(expectedSecretHash))
        {
            return false;
        }

        var actual = HashSecret(normalizedSecret);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expectedSecretHash),
            Encoding.ASCII.GetBytes(actual));
    }

    private string CreateChecksum(string keyId, string secret)
    {
        using var hmac = new HMACSHA256(_secrets.GetPepper());
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(keyId + secret));
        return Base32Crockford.Encode(hash.AsSpan(0, 5));
    }
}
