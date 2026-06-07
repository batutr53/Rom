namespace MacroApp.Licensing.Client.Integrity;

public interface IClientIntegrityService
{
    Task<string> ComputeCurrentIntegrityHashAsync(CancellationToken cancellationToken);
}
