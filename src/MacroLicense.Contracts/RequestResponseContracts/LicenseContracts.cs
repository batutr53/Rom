using MacroLicense.Contracts.SharedEnums;

namespace MacroLicense.Contracts.RequestResponseContracts;

public sealed record StartTrialRequest(
    string? Email,
    string? Password,
    string DeviceFingerprintHash,
    string DevicePublicKeyPem,
    string DeviceName,
    string OsVersion,
    string AppVersion);

public sealed record ActivateLicenseRequest(
    string LicenseKey,
    string DeviceFingerprintHash,
    string DevicePublicKeyPem,
    string DeviceName,
    string OsVersion,
    string AppVersion,
    string ChallengeNonce,
    string Signature);

public sealed record ResumeLicenseRequest(
    string DeviceFingerprintHash,
    string DevicePublicKeyPem,
    string DeviceName,
    string OsVersion,
    string AppVersion);

public sealed record LicenseSessionResponse(
    bool IsValid,
    LicensePlan Plan,
    Guid LicenseId,
    Guid DeviceId,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset ServerTimeUtc,
    string SessionToken,
    DateTimeOffset SessionExpiresAtUtc,
    DateTimeOffset OfflineGraceUntilUtc,
    int? MaxClients,
    bool UnlimitedClients,
    DateTimeOffset? UnlimitedClientsUntilUtc,
    IReadOnlyList<string> Features,
    string? Reason = null);

public sealed record ValidationChallengeRequest(
    Guid DeviceId,
    Guid LicenseId,
    DeviceChallengePurpose Purpose);

public sealed record ValidationChallengeResponse(
    string Nonce,
    DateTimeOffset ExpiresAtUtc);

public sealed record ValidateLicenseRequest(
    Guid LicenseId,
    Guid DeviceId,
    string DeviceFingerprintHash,
    string AppVersion,
    DateTimeOffset TimestampUtc,
    string Nonce,
    string Signature,
    string? ClientIntegrityHash);

public sealed record HeartbeatRequest(
    Guid LicenseId,
    Guid DeviceId,
    string SessionToken,
    DateTimeOffset TimestampUtc,
    string Nonce,
    string Signature,
    string AppVersion,
    string? ClientIntegrityHash);
