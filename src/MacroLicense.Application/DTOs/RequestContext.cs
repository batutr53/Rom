namespace MacroLicense.Application.DTOs;

public sealed record RequestContext(
    string IpAddress,
    string IpHash,
    string? UserAgent,
    string CorrelationId,
    Guid? UserId);
