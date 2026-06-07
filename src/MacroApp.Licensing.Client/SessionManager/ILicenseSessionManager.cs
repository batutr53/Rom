namespace MacroApp.Licensing.Client.SessionManager;

public interface ILicenseSessionManager
{
    event EventHandler<LicenseInvalidatedEventArgs>? LicenseInvalidated;
    Task<ClientLicenseSession?> LoadEncryptedSessionAsync(CancellationToken cancellationToken);
    Task SaveEncryptedSessionAsync(ClientLicenseSession session, CancellationToken cancellationToken);
    Task ClearSessionAsync(CancellationToken cancellationToken);
    Task<ClientLicenseSession?> RefreshIfNeededAsync(CancellationToken cancellationToken);
    Task StartHeartbeatLoopAsync(CancellationToken cancellationToken);
    Task StopHeartbeatLoopAsync();
}

public sealed class LicenseInvalidatedEventArgs : EventArgs
{
    public LicenseInvalidatedEventArgs(string reason)
    {
        Reason = reason;
    }

    public string Reason { get; }
}
