using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroLicense.Api.Controllers;

[Authorize(Policy = "AdminOnly")]
[Route("api/admin/license-keys")]
public sealed class AdminLicenseKeysController : ApiControllerBase
{
    private readonly ILicenseKeyAdminService _keys;

    public AdminLicenseKeysController(ILicenseKeyAdminService keys)
    {
        _keys = keys;
    }

    [HttpPost("generate")]
    public async Task<IActionResult> Generate(GenerateLicenseKeysRequest request, CancellationToken cancellationToken)
    {
        var adminId = GetCurrentUserId() ?? Guid.Empty;
        return ToActionResult(await _keys.GenerateAsync(request, adminId, cancellationToken).ConfigureAwait(false));
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        return Ok(await _keys.ListAsync(cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid id, RevokeLicenseRequest request, CancellationToken cancellationToken)
    {
        var adminId = GetCurrentUserId() ?? Guid.Empty;
        return ToActionResult(await _keys.RevokeKeyAsync(id, request.Reason, adminId, cancellationToken).ConfigureAwait(false));
    }
}
