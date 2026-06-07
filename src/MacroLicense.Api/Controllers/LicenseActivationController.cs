using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MacroLicense.Api.Controllers;

[Route("api/licenses")]
public sealed class LicenseActivationController : ApiControllerBase
{
    private readonly ILicenseActivationService _activation;
    private readonly IIpHashService _ipHashService;

    public LicenseActivationController(ILicenseActivationService activation, IIpHashService ipHashService)
    {
        _activation = activation;
        _ipHashService = ipHashService;
    }

    [AllowAnonymous]
    [EnableRateLimiting("license-activate")]
    [HttpPost("activate")]
    public async Task<IActionResult> Activate(ActivateLicenseRequest request, CancellationToken cancellationToken)
    {
        var context = CreateRequestContext(_ipHashService);
        return ToActionResult(await _activation.ActivateAsync(request, context, context.UserId, cancellationToken).ConfigureAwait(false));
    }

    [Authorize]
    [HttpPost("resume")]
    public async Task<IActionResult> Resume(ResumeLicenseRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var context = CreateRequestContext(_ipHashService);
        return ToActionResult(await _activation.ResumeAsync(request, context, userId.Value, cancellationToken).ConfigureAwait(false));
    }
}
