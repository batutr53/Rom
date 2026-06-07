namespace MacroApp.Licensing.Client.DeviceFingerprint;

public interface IDeviceFingerprintService
{
    Task<DeviceFingerprintResult> GetFingerprintAsync(CancellationToken cancellationToken);
}

public sealed record DeviceFingerprintResult(string FingerprintHash, string NormalizedPayload);
