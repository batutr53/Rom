using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroLicense.Api.Controllers;

[Route("api/devices")]
public sealed class DevicesController : ApiControllerBase
{
    private readonly IDeviceService _devices;
    private readonly IIpHashService _ipHashService;

    public DevicesController(IDeviceService devices, IIpHashService ipHashService)
    {
        _devices = devices;
        _ipHashService = ipHashService;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDeviceRequest request, CancellationToken cancellationToken)
    {
        var context = CreateRequestContext(_ipHashService);
        return ToActionResult(await _devices.RegisterAsync(request, context, context.UserId, cancellationToken).ConfigureAwait(false));
    }
}
