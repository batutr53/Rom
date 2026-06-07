using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroLicense.Api.Controllers;

[Route("api/licenses")]
public sealed class LicenseValidationController : ApiControllerBase
{
    private readonly IDeviceChallengeService _challenges;
    private readonly ILicenseValidationService _validation;
    private readonly IIpHashService _ipHashService;

    public LicenseValidationController(
        IDeviceChallengeService challenges,
        ILicenseValidationService validation,
        IIpHashService ipHashService)
    {
        _challenges = challenges;
        _validation = validation;
        _ipHashService = ipHashService;
    }

    [AllowAnonymous]
    [HttpPost("validate/challenge")]
    public async Task<IActionResult> Challenge(ValidationChallengeRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _challenges.CreateAsync(request, CreateRequestContext(_ipHashService), cancellationToken).ConfigureAwait(false));
    }

    [AllowAnonymous]
    [HttpPost("validate")]
    public async Task<IActionResult> Validate(ValidateLicenseRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _validation.ValidateAsync(request, CreateRequestContext(_ipHashService), cancellationToken).ConfigureAwait(false));
    }

    [AllowAnonymous]
    [HttpPost("heartbeat")]
    public async Task<IActionResult> Heartbeat(HeartbeatRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _validation.HeartbeatAsync(request, CreateRequestContext(_ipHashService), cancellationToken).ConfigureAwait(false));
    }
}
