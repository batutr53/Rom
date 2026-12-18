using MacroLicense.Api.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MacroLicense.Api.Controllers;

[Authorize(Policy = "AdminOnly")]
[Route("api/admin/operations")]
public sealed class AdminOperationsController : ApiControllerBase
{
    private readonly AdminOperationsStore _store;

    public AdminOperationsController(AdminOperationsStore store)
    {
        _store = store;
    }

    [HttpGet("sales-records")]
    public async Task<IActionResult> SalesRecords(CancellationToken cancellationToken)
    {
        return Ok(await _store.ListSalesRecordsAsync(cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("sales-records")]
    public async Task<IActionResult> CreateSalesRecord(CreateAdminSalesRecordRequest request, CancellationToken cancellationToken)
    {
        var item = await _store.CreateSalesRecordAsync(request, cancellationToken).ConfigureAwait(false);
        return CreatedAtAction(nameof(SalesRecords), new { id = item.Id }, item);
    }

    [HttpPut("sales-records/{id:guid}")]
    public async Task<IActionResult> UpdateSalesRecord(Guid id, UpdateAdminSalesRecordRequest request, CancellationToken cancellationToken)
    {
        var item = await _store.UpdateSalesRecordAsync(id, request, cancellationToken).ConfigureAwait(false);
        return item is null
            ? NotFound(new ApiErrorResponse("NotFound", "Sales record was not found."))
            : Ok(item);
    }

    [HttpGet("support-cases")]
    public async Task<IActionResult> SupportCases(CancellationToken cancellationToken)
    {
        return Ok(await _store.ListSupportCasesAsync(cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("support-cases")]
    public async Task<IActionResult> CreateSupportCase(CreateAdminSupportCaseRequest request, CancellationToken cancellationToken)
    {
        var item = await _store.CreateSupportCaseAsync(request, cancellationToken).ConfigureAwait(false);
        return CreatedAtAction(nameof(SupportCases), new { id = item.Id }, item);
    }

    [HttpPut("support-cases/{id:guid}")]
    public async Task<IActionResult> UpdateSupportCase(Guid id, UpdateAdminSupportCaseRequest request, CancellationToken cancellationToken)
    {
        var item = await _store.UpdateSupportCaseAsync(id, request, cancellationToken).ConfigureAwait(false);
        return item is null
            ? NotFound(new ApiErrorResponse("NotFound", "Support case was not found."))
            : Ok(item);
    }

    [HttpPost("diagnostics/summary")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> DiagnosticsSummary(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length <= 0 || !file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ApiErrorResponse("ValidationFailed", "Diagnostics zip file is required."));
        }

        return Ok(await DiagnosticsSummaryService.SummarizeAsync(file, cancellationToken).ConfigureAwait(false));
    }
}
