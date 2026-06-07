using System.Security.Cryptography;
using MacroApp.Licensing.Client.Options;
using MacroApp.Licensing.Client.SecureStorage;
using Microsoft.Extensions.Options;

namespace MacroApp.Licensing.Client.DeviceKeyStore;

public sealed class DeviceKeyStoreService : IDeviceKeyStoreService
{
    private readonly ISecureStorage _storage;
    private readonly LicensingClientOptions _options;

    public DeviceKeyStoreService(ISecureStorage storage, IOptions<LicensingClientOptions> options)
    {
        _storage = storage;
        _options = options.Value;
    }

    public async Task<string> GetOrCreatePublicKeyPemAsync(CancellationToken cancellationToken)
    {
        using var key = await LoadOrCreateAsync(cancellationToken).ConfigureAwait(false);
        return key.ExportSubjectPublicKeyInfoPem();
    }

    public async Task<string> SignAsync(byte[] payload, CancellationToken cancellationToken)
    {
        using var key = await LoadOrCreateAsync(cancellationToken).ConfigureAwait(false);
        var signature = key.SignData(payload, HashAlgorithmName.SHA256);
        return Convert.ToBase64String(signature);
    }

    private async Task<ECDsa> LoadOrCreateAsync(CancellationToken cancellationToken)
    {
        var stored = await _storage.LoadAsync(_options.DeviceKeyFileName, cancellationToken).ConfigureAwait(false);
        if (stored is { Length: > 0 })
        {
            var loaded = ECDsa.Create();
            loaded.ImportPkcs8PrivateKey(stored, out _);
            return loaded;
        }

        var created = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        await _storage.SaveAsync(_options.DeviceKeyFileName, created.ExportPkcs8PrivateKey(), cancellationToken).ConfigureAwait(false);
        return created;
    }
}
