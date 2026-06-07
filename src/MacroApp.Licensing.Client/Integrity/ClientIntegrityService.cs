using System.Security.Cryptography;
using System.Text;

namespace MacroApp.Licensing.Client.Integrity;

public sealed class ClientIntegrityService : IClientIntegrityService
{
    public async Task<string> ComputeCurrentIntegrityHashAsync(CancellationToken cancellationToken)
    {
        var baseDir = AppContext.BaseDirectory;
        var files = Directory.EnumerateFiles(baseDir, "*.*", SearchOption.TopDirectoryOnly)
            .Where(path => path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
            .ToList();

        using var sha = SHA256.Create();
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var nameBytes = Encoding.UTF8.GetBytes(Path.GetFileName(file).ToUpperInvariant());
            sha.TransformBlock(nameBytes, 0, nameBytes.Length, null, 0);
            await using var stream = File.OpenRead(file);
            var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
            sha.TransformBlock(hash, 0, hash.Length, null, 0);
        }

        sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return Convert.ToHexString(sha.Hash ?? Array.Empty<byte>());
    }
}
