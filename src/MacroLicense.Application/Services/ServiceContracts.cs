using MacroLicense.Application.Common;
using MacroLicense.Application.DTOs;
using MacroLicense.Contracts.RequestResponseContracts;

namespace MacroLicense.Application.Services;

public interface IUserAccountService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, RequestContext context, CancellationToken cancellationToken);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, RequestContext context, CancellationToken cancellationToken);
    Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken);
}

public interface IDeviceService
{
    Task<Result<DeviceResponse>> RegisterAsync(RegisterDeviceRequest request, RequestContext context, Guid? userId, CancellationToken cancellationToken);
}

public interface ITrialService
{
    Task<Result<LicenseSessionResponse>> StartTrialAsync(StartTrialRequest request, RequestContext context, CancellationToken cancellationToken);
}

public interface ILicenseActivationService
{
    Task<Result<LicenseSessionResponse>> ActivateAsync(ActivateLicenseRequest request, RequestContext context, Guid? userId, CancellationToken cancellationToken);
    Task<Result<LicenseSessionResponse>> ResumeAsync(ResumeLicenseRequest request, RequestContext context, Guid userId, CancellationToken cancellationToken);
}

public interface IDeviceChallengeService
{
    Task<Result<ValidationChallengeResponse>> CreateAsync(ValidationChallengeRequest request, RequestContext context, CancellationToken cancellationToken);
}

public interface ILicenseValidationService
{
    Task<Result<LicenseSessionResponse>> ValidateAsync(ValidateLicenseRequest request, RequestContext context, CancellationToken cancellationToken);
    Task<Result<LicenseSessionResponse>> HeartbeatAsync(HeartbeatRequest request, RequestContext context, CancellationToken cancellationToken);
}

public interface ILicenseKeyAdminService
{
    Task<Result<GenerateLicenseKeysResponse>> GenerateAsync(GenerateLicenseKeysRequest request, Guid adminUserId, CancellationToken cancellationToken);
    Task<IReadOnlyList<LicenseKeyListItem>> ListAsync(CancellationToken cancellationToken);
    Task<Result> RevokeKeyAsync(Guid id, string reason, Guid adminUserId, CancellationToken cancellationToken);
}

public interface IAdminLicenseService
{
    Task<Result> RevokeLicenseAsync(Guid id, string reason, Guid adminUserId, CancellationToken cancellationToken);
    Task<Result> ExtendLicenseAsync(Guid id, ExtendLicenseRequest request, Guid adminUserId, CancellationToken cancellationToken);
    Task<Result> ResetDeviceAsync(Guid id, string reason, Guid adminUserId, CancellationToken cancellationToken);
    Task<Result> BlockDeviceAsync(Guid deviceId, string reason, Guid adminUserId, CancellationToken cancellationToken);
}

public interface IAuditLogService
{
    Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken);
    Task<IReadOnlyList<AuditLogListItem>> ListAsync(CancellationToken cancellationToken);
}

public sealed record AuditLogEntry(
    Guid? UserId,
    Guid? DeviceId,
    Guid? LicenseId,
    string EventType,
    string Severity,
    string? IpHash,
    string Message,
    object? Metadata);
