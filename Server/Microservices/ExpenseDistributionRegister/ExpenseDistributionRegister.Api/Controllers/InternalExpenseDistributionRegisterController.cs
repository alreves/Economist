using ExpenseDistributionRegister.Api.Models;
using ExpenseDistributionRegister.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseDistributionRegister.Api.Controllers;

[ApiController]
[Route("api/internal/expense-distribution-register")]
public sealed class InternalExpenseDistributionRegisterController : ControllerBase
{
    private readonly ExpenseDistributionRegisterWorkspaceService _service;

    public InternalExpenseDistributionRegisterController(
        ExpenseDistributionRegisterWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet("month")]
    public async Task<ActionResult<IReadOnlyList<ExpenseDistributionRegisterPairDto>>> GetMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        try
        {
            var workspace = await _service.GetByMonthAsync(
                year,
                month,
                cancellationToken: cancellationToken);
            return Ok(workspace.Entries.Select(entry =>
                new ExpenseDistributionRegisterPairDto
                {
                    SourceSubdivisionId = entry.SourceSubdivisionId,
                    SourceSubdivisionName = entry.SourceSubdivisionName,
                    RecipientSubdivisionId = entry.RecipientSubdivisionId,
                    RecipientSubdivisionName = entry.RecipientSubdivisionName,
                    Level = entry.Level
                }).ToList());
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }
}
