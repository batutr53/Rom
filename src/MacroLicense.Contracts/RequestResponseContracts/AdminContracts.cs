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

public sealed record CreateAdminUserRequest(
    string Email,
    string Password,
    string? Role);

public sealed record UpdateAdminUserPasswordRequest(
    string Password);

public sealed record SetAdminUserBlockRequest(
    bool IsBlocked,
    string? Reason);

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

public sealed record AdminSalesRecordListItem(
    Guid Id,
    DateTimeOffset CreatedAtUtc,
    string CustomerEmail,
    string Plan,
    decimal Amount,
    string Currency,
    string Channel,
    string Status,
    string? LicenseKeyId,
    Guid? LicenseId,
    string PaymentReference,
    string DeliveryStatus,
    DateTimeOffset? DeliveredAtUtc,
    string Notes);

public sealed record CreateAdminSalesRecordRequest(
    string CustomerEmail,
    string Plan,
    decimal Amount,
    string Currency,
    string Channel,
    string Status,
    string? LicenseKeyId,
    Guid? LicenseId,
    string? PaymentReference,
    string? DeliveryStatus,
    string? Notes);

public sealed record UpdateAdminSalesRecordRequest(
    string? Status,
    string? PaymentReference,
    string? DeliveryStatus,
    string? Notes);

public sealed record AdminSupportCaseListItem(
    Guid Id,
    DateTimeOffset CreatedAtUtc,
    string CustomerEmail,
    string Subject,
    string Status,
    string Priority,
    string? DiagnosticsFileName,
    Guid? UserId,
    Guid? LicenseId,
    string Notes);

public sealed record CreateAdminSupportCaseRequest(
    string CustomerEmail,
    string Subject,
    string Status,
    string Priority,
    string? DiagnosticsFileName,
    Guid? UserId,
    Guid? LicenseId,
    string? Notes);

public sealed record UpdateAdminSupportCaseRequest(
    string? Status,
    string? Priority,
    string? DiagnosticsFileName,
    string? Notes);

public sealed record AdminDiagnosticsSummaryResponse(
    string FileName,
    string AppVersion,
    string Os,
    string MachineName,
    string ProfileName,
    string GameModule,
    int ClientCount,
    int EnabledClientCount,
    int TargetBoundClientCount,
    int RecentErrorCount,
    int HealthScore,
    int QaScore,
    IReadOnlyList<string> QaWarnings,
    IReadOnlyList<string> PerformanceRecommendations,
    IReadOnlyList<string> RecentErrors,
    IReadOnlyList<string> Issues,
    IReadOnlyList<string> Recommendations,
    string PrimaryCategory,
    string Severity,
    string SuggestedAction,
    string CustomerReply);
