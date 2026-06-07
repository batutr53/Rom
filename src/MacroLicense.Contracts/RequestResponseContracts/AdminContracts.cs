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
