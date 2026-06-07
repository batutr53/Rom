using System.Net;
using System.Security.Cryptography;
using System.Text;
using MacroLicense.Application.Security;

namespace MacroLicense.Infrastructure.Crypto;

public sealed class HmacIpHasher : IIpHashService
{
    private readonly IServerSecretProvider _secrets;

    public HmacIpHasher(IServerSecretProvider secrets)
    {
        _secrets = secrets;
    }

    public string NormalizeIp(string ipAddress)
    {
        if (!IPAddress.TryParse(ipAddress, out var parsed))
        {
            throw new ArgumentException("Invalid IP address.", nameof(ipAddress));
        }

        if (parsed.IsIPv4MappedToIPv6)
        {
            parsed = parsed.MapToIPv4();
        }

        return parsed.ToString().ToUpperInvariant();
    }

    public string HashIp(string ipAddress)
    {
        using var hmac = new HMACSHA256(_secrets.GetPepper());
        var normalized = NormalizeIp(ipAddress);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(normalized)));
    }
}
