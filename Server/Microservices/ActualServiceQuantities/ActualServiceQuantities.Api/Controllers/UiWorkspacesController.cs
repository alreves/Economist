using ActualServiceQuantities.Api.Models;
using ActualServiceQuantities.Api.Services;
using Economist.Documents;
using Microsoft.AspNetCore.Mvc;

namespace ActualServiceQuantities.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly IActualServiceQuantityWorkspaceService _workspaceService;

    public UiWorkspacesController(IActualServiceQuantityWorkspaceService workspaceService)
    {
        _workspaceService = workspaceService;
    }

    [HttpGet("actual-service-quantities")]
    public async Task<ActionResult<ActualServiceQuantitiesWorkspaceDto>> GetByMonth(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? serviceParentId,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (from.HasValue || to.HasValue)
            {
                if (!from.HasValue || !to.HasValue || from > to)
                {
                    throw new ArgumentException("Укажите корректный период: дата начала не позже даты окончания.");
                }

                return Ok(await _workspaceService.GetByPeriodAsync(
                    from.Value,
                    to.Value,
                    serviceParentId,
                    sortBy,
                    sortDirection,
                    cancellationToken,
                    page,
                    pageSize));
            }

            return Ok(await _workspaceService.GetByMonthAsync(
                year,
                month,
                serviceParentId,
                sortBy,
                sortDirection,
                cancellationToken,
                page,
                pageSize));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpGet("actual-service-quantities/form")]
    public async Task<ActionResult<ActualServiceQuantityDocumentFormDto>> GetForm(
        [FromQuery] ulong? id,
        [FromQuery] DateOnly? periodMonth,
        CancellationToken cancellationToken)
    {
        var form = await _workspaceService.GetFormAsync(id, periodMonth, cancellationToken);
        return form is null ? NotFound() : Ok(form);
    }
}
