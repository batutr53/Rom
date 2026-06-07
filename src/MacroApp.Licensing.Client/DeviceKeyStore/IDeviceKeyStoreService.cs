namespace MacroApp.Licensing.Client.DeviceKeyStore;

public interface IDeviceKeyStoreService
{
    Task<string> GetOrCreatePublicKeyPemAsync(CancellationToken cancellationToken);
    Task<string> SignAsync(byte[] payload, CancellationToken cancellationToken);
}
