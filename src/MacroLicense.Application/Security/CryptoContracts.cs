using MacroLicense.Domain.Enums;
using MacroLicense.Domain.ValueObjects;

namespace MacroLicense.Application.Security;

public interface ICryptoRandomService
{
    byte[] GetBytes(int byteCount);
    string GetBase64Url(int byteCount);
}

public interface ILicenseKeyGenerator
{
    GeneratedLicenseKey Generate(LicensePlan plan);
    ParsedLicenseKey? TryParse(string plainTextKey);
    string HashSecret(string normalizedSecret);
    bool VerifySecret(string expectedSecretHash, string normalizedSecret);
}

public sealed record ParsedLicenseKey(string KeyId, string Secret, string Checksum, string NormalizedKey);

public interface IIpHashService
{
    string NormalizeIp(string ipAddress);
    string HashIp(string ipAddress);
}

public interface IDeviceSignatureVerifier
{
    bool VerifyPemSignature(string publicKeyPem, byte[] payload, string base64Signature);
}

public interface ISessionTokenSigner
{
    SignedLicenseSession Sign(LicenseSessionDescriptor descriptor);
}

public sealed record LicenseSessionDescriptor(
    string SessionTokenId,
    Guid? UserId,
    Guid LicenseId,
    Guid DeviceId,
    LicensePlan Plan,
    int? MaxClients,
    bool UnlimitedClients,
    DateTimeOffset? UnlimitedClientsUntilUtc,
    IReadOnlyList<string> Features,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset OfflineGraceUntilUtc);

public sealed record SignedLicenseSession(
    string Token,
    string TokenId,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset OfflineGraceUntilUtc);

public interface INonceStore
{
    Task<bool> TryReserveAsync(string purpose, string nonce, TimeSpan ttl, CancellationToken cancellationToken);
    Task MarkUsedAsync(string purpose, string nonce, TimeSpan ttl, CancellationToken cancellationToken);
}
