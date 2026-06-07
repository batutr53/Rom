using System.Security.Claims;
using MacroLicense.Api.Middleware;
using MacroLicense.Application.Common;
using MacroLicense.Application.DTOs;
using MacroLicense.Application.Security;
using MacroLicense.Contracts.RequestResponseContracts;
using Microsoft.AspNetCore.Mvc;

namespace MacroLicense.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected RequestContext CreateRequestContext(IIpHashService ipHashService)
    {
        var ip = HttpContext.Items.TryGetValue(RealIpMiddleware.ItemKey, out var value)
            ? value?.ToString() ?? "127.0.0.1"
            : HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var correlationId = HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var id)
            ? id?.ToString() ?? Guid.NewGuid().ToString("N")
            : Guid.NewGuid().ToString("N");

        return new RequestContext(
            ip,
            ipHashService.HashIp(ip),
            Request.Headers.UserAgent.ToString(),
            correlationId,
            GetCurrentUserId());
    }

    protected Guid? GetCurrentUserId()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(id, out var parsed) ? parsed : null;
    }

    protected IActionResult ToActionResult<T>(Result<T> result)
    {
        if (result.Succeeded && result.Value is not null)
        {
            return Ok(result.Value);
        }

        return StatusCode(MapStatus(result.Code), new ApiErrorResponse(result.Code, result.Message));
    }

    protected IActionResult ToActionResult(Result result)
    {
        if (result.Succeeded)
        {
            return Ok();
        }

        return StatusCode(MapStatus(result.Code), new ApiErrorResponse(result.Code, result.Message));
    }

    private static int MapStatus(string code)
    {
        return code switch
        {
            "NotFound" or "LicenseNotFound" => StatusCodes.Status404NotFound,
            "TrialAlreadyUsed" or "DeviceBlocked" or "IpBlocked" or "LicenseInactive" or "LicenseDeviceMismatch" or "ForceUpdateRequired" => StatusCodes.Status403Forbidden,
            "ReplayDetected" => StatusCodes.Status409Conflict,
            "ValidationFailed" or "InvalidLicenseKey" or "SignatureInvalid" or "TimestampInvalid" or "ChallengeInvalid" => StatusCodes.Status400BadRequest,
            "InvalidCredentials" => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status400BadRequest
        };
    }
}
