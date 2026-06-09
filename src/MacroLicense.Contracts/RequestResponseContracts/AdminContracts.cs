using MacroLicense.Contracts.SharedEnums;

namespace MacroLicense.Contracts.RequestResponseContracts;

public sealed record GenerateLicenseKeysRequest(
    LicensePlan Plan,
    int Count,
    string? Notes);

public sealed record GenerateLicenseKeysResponse(
    Guid BatchId,
    IReadOnlyList<string> Keys);

public sealed record LicenseKeyListItem(
    Guid Id,
    string KeyId,
    LicensePlan Plan,
    LicenseKeyStatus Status,
    DateTimeOffset GeneratedAtUtc,
    DateTimeOffset? ActivatedAtUtc,
    Guid? ActivatedByUserId,
    Guid? ActivatedLicenseId,
    string? Notes,
    Guid? BatchId);

public sealed record RevokeLicenseRequest(string Reason);

public sealed record AdminLicenseListItem(
    Guid Id,
    Guid? UserId,
    LicensePlan Plan,
    string LicenseType,
    string Status,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? UnlimitedClientsUntilUtc,
    int MaxDevices,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? RevokedAtUtc,
    string? RevokeReason);

public sealed record ExtendLicenseRequest(
    int Days,
    bool ExtendUnlimitedClients,
    string? Reason);

public sealed record BlockDeviceRequest(string Reason);

public sealed record AuditLogListItem(
    Guid Id,
    Guid? UserId,
    Guid? DeviceId,
    Guid? LicenseId,
    string EventType,
    string Severity,
    string Message,
    DateTimeOffset CreatedAtUtc);

public sealed record AdminUserListItem(
    Guid Id,
    string Email,
    bool IsBlocked,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LastLoginAtUtc,
    int ActiveLicenseCount,
    DateTimeOffset? LatestLicenseExpiresAtUtc);

public sealed record AdminDeviceListItem(
    Guid Id,
    string DeviceName,
    string OsVersion,
    string AppVersion,
    string DeviceFingerprintHash,
    bool IsBlocked,
    string? BlockReason,
    DateTimeOffset FirstSeenAtUtc,
    DateTimeOffset LastSeenAtUtc);

public sealed record AdminUserDetailResponse(
    AdminUserListItem User,
    IReadOnlyList<AdminLicenseListItem> Licenses,
    IReadOnlyList<AdminDeviceListItem> Devices,
    IReadOnlyList<AuditLogListItem> AuditLogs);
