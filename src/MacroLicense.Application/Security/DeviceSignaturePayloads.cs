using System.Security.Cryptography;
using System.Text;

namespace MacroLicense.Application.Security;

public static class DeviceSignaturePayloads
{
    public static byte[] ForLicenseActivation(
        string licenseKey,
        string deviceFingerprintHash,
        string appVersion,
        string nonce)
    {
        return Utf8Lines("ActivateLicense", Normalize(licenseKey), deviceFingerprintHash, appVersion, nonce);
    }

    public static byte[] ForValidation(
        Guid licenseId,
        Guid deviceId,
        string deviceFingerprintHash,
        string appVersion,
        DateTimeOffset timestampUtc,
        string nonce,
        string? clientIntegrityHash)
    {
        return Utf8Lines(
            "ValidateLicense",
            licenseId.ToString("D"),
            deviceId.ToString("D"),
            deviceFingerprintHash,
            appVersion,
            timestampUtc.UtcDateTime.ToString("O"),
            nonce,
            clientIntegrityHash ?? string.Empty);
    }

    public static byte[] ForHeartbeat(
        Guid licenseId,
        Guid deviceId,
        string sessionToken,
        string appVersion,
        DateTimeOffset timestampUtc,
        string nonce,
        string? clientIntegrityHash)
    {
        return Utf8Lines(
            "Heartbeat",
            licenseId.ToString("D"),
            deviceId.ToString("D"),
            Sha256Base64Url(sessionToken),
            appVersion,
            timestampUtc.UtcDateTime.ToString("O"),
            nonce,
            clientIntegrityHash ?? string.Empty);
    }

    public static byte[] ForHttpRequest(
        string method,
        string path,
        string body,
        Guid deviceId,
        DateTimeOffset timestampUtc,
        string nonce)
    {
        return Utf8Lines(
            method.ToUpperInvariant(),
            path,
            Sha256Base64Url(body),
            deviceId.ToString("D"),
            timestampUtc.UtcDateTime.ToString("O"),
            nonce);
    }

    private static byte[] Utf8Lines(params string[] parts)
    {
        return Encoding.UTF8.GetBytes(string.Join('\n', parts));
    }

    private static string Normalize(string value)
    {
        return value.Trim().ToUpperInvariant();
    }

    private static string Sha256Base64Url(string value)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
