using Articles.Api.Models;
using Articles.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Articles.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly IIncomeExpensesItemService _service;

    public UiWorkspacesController(IIncomeExpensesItemService service)
    {
        _service = service;
    }

    [HttpGet("income-expenses-items")]
    public async Task<ActionResult<IncomeExpensesItemsWorkspaceDto>> GetIncomeExpensesItems(
        [FromQuery] int? parentId,
        CancellationToken cancellationToken)
    {
        var all = await _service.GetAllAsync(cancellationToken);
        var children = all
            .Where(x => x.ParentId == parentId)
            .OrderBy(x => x.IsFolder ? 0 : 1)
            .ThenBy(x => x.Name)
            .ToList();
        var path = parentId is null
            ? []
            : await _service.GetPathAsync(parentId.Value, cancellationToken) ?? [];
        return Ok(new IncomeExpensesItemsWorkspaceDto
        {
            Children = children,
            Path = path,
            All = all
        });
    }
}
