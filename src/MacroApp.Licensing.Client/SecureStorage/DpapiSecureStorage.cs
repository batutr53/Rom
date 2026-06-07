using System.Security.Cryptography;
using MacroApp.Licensing.Client.Options;
using Microsoft.Extensions.Options;

namespace MacroApp.Licensing.Client.SecureStorage;

public sealed class DpapiSecureStorage : ISecureStorage
{
    private readonly LicensingClientOptions _options;

    public DpapiSecureStorage(IOptions<LicensingClientOptions> options)
    {
        _options = options.Value;
    }

    public async Task SaveAsync(string name, byte[] plaintext, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_options.StorageDirectory);
        var protectedBytes = ProtectedData.Protect(plaintext, GetEntropy(name), DataProtectionScope.CurrentUser);
        await File.WriteAllBytesAsync(PathFor(name), protectedBytes, cancellationToken).ConfigureAwait(false);
    }

    public async Task<byte[]?> LoadAsync(string name, CancellationToken cancellationToken)
    {
        var path = PathFor(name);
        if (!File.Exists(path))
        {
            return null;
        }

        var protectedBytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        return ProtectedData.Unprotect(protectedBytes, GetEntropy(name), DataProtectionScope.CurrentUser);
    }

    public Task DeleteAsync(string name, CancellationToken cancellationToken)
    {
        var path = PathFor(name);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string PathFor(string name) => Path.Combine(_options.StorageDirectory, name);

    private static byte[] GetEntropy(string name)
    {
        return System.Text.Encoding.UTF8.GetBytes($"MacroApp.Licensing.Client:{name}");
    }
}
