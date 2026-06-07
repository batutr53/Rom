using System.Security.Cryptography;
using MacroLicense.Application.Security;

namespace MacroLicense.Infrastructure.Crypto;

public sealed class EcdsaSignatureVerifier : IDeviceSignatureVerifier
{
    public bool VerifyPemSignature(string publicKeyPem, byte[] payload, string base64Signature)
    {
        try
        {
            var signature = Convert.FromBase64String(base64Signature);
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(publicKeyPem);
            return ecdsa.VerifyData(payload, signature, HashAlgorithmName.SHA256);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
