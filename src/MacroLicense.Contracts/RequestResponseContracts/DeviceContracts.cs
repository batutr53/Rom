namespace MacroLicense.Contracts.RequestResponseContracts;

public sealed record RegisterDeviceRequest(
    string DeviceFingerprintHash,
    string DevicePublicKeyPem,
    string DeviceName,
    string OsVersion,
    string AppVersion);

public sealed record DeviceResponse(
    Guid DeviceId,
    bool IsNew,
    bool IsBlocked,
    string? BlockReason);
