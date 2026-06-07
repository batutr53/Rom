using System.Security.Cryptography;
using MacroLicense.Application.Security;

namespace MacroLicense.Infrastructure.Crypto;

public sealed class CryptoRandomService : ICryptoRandomService
{
    public byte[] GetBytes(int byteCount)
    {
        if (byteCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(byteCount));
        }

        return RandomNumberGenerator.GetBytes(byteCount);
    }

    public string GetBase64Url(int byteCount)
    {
        return Convert.ToBase64String(GetBytes(byteCount)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
