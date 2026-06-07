using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MacroLicense.Api.Controllers;

[Route("api/licenses/trial")]
public sealed class TrialController : ApiControllerBase
{
    private readonly ITrialService _trials;
    private readonly IIpHashService _ipHashService;

    public TrialController(ITrialService trials, IIpHashService ipHashService)
    {
        _trials = trials;
        _ipHashService = ipHashService;
    }

    [AllowAnonymous]
    [EnableRateLimiting("trial-start")]
    [HttpPost("start")]
    public async Task<IActionResult> Start(StartTrialRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _trials.StartTrialAsync(request, CreateRequestContext(_ipHashService), cancellationToken).ConfigureAwait(false));
    }
}
