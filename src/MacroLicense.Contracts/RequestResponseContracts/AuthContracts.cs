namespace MacroLicense.Contracts.RequestResponseContracts;

public sealed record RegisterRequest(
    string Email,
    string Password,
    DeviceInfoDto DeviceInfo,
    string DeviceFingerprintHash,
    string DevicePublicKeyPem);

public sealed record LoginRequest(
    string Email,
    string Password,
    string DeviceFingerprintHash,
    string DevicePublicKeyPem);

public sealed record AuthResponse(
    Guid UserId,
    string Email,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken);

public sealed record RefreshTokenRequest(string RefreshToken);
