using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MacroLicense.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController : ApiControllerBase
{
    private readonly IUserAccountService _accounts;
    private readonly IIpHashService _ipHashService;

    public AuthController(IUserAccountService accounts, IIpHashService ipHashService)
    {
        _accounts = accounts;
        _ipHashService = ipHashService;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _accounts.RegisterAsync(request, CreateRequestContext(_ipHashService), cancellationToken).ConfigureAwait(false));
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _accounts.LoginAsync(request, CreateRequestContext(_ipHashService), cancellationToken).ConfigureAwait(false));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        return ToActionResult(await _accounts.RefreshAsync(request, cancellationToken).ConfigureAwait(false));
    }

    [Authorize]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        return Ok();
    }
}
