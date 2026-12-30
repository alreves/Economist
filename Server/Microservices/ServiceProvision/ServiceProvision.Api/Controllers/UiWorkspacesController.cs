using Economist.Documents;
using Microsoft.AspNetCore.Mvc;
using ServiceProvision.Api.Models;
using ServiceProvision.Api.Services;

namespace ServiceProvision.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly ISubdivisionServiceProvisionWorkspaceService _service;

    public UiWorkspacesController(ISubdivisionServiceProvisionWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet("subdivision-service-provision")]
    public async Task<ActionResult<SubdivisionServiceProvisionWorkspaceDto>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await _service.GetByMonthAsync(
                year,
                month,
                sortBy,
                sortDirection,
                cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("subdivision-service-provision/form")]
    public async Task<ActionResult<SubdivisionServiceProvisionDocumentFormDto>> GetForm(
        [FromQuery] ulong? id,
        [FromQuery] DateOnly? periodMonth,
        CancellationToken cancellationToken)
    {
        var form = await _service.GetFormAsync(id, periodMonth, cancellationToken);
        return form is null ? NotFound() : Ok(form);
    }
}
