namespace MacroApp.Licensing.Client.SecureStorage;

public interface ISecureStorage
{
    Task SaveAsync(string name, byte[] plaintext, CancellationToken cancellationToken);
    Task<byte[]?> LoadAsync(string name, CancellationToken cancellationToken);
    Task DeleteAsync(string name, CancellationToken cancellationToken);
}
