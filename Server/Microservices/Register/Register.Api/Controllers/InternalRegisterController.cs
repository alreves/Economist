using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Register.Api.Models;
using Register.DataAccess;

namespace Register.Api.Controllers;

[ApiController]
[Route("api/internal/register")]
public sealed class InternalRegisterController : ControllerBase
{
    private readonly RegisterDbContext _dbContext;

    public InternalRegisterController(RegisterDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("month")]
    public async Task<ActionResult<IReadOnlyList<RegisterCalculationEntryDto>>> GetMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: "Некорректный период.");
        }

        var start = new DateOnly(year, month, 1);
        return Ok(await GetEntriesAsync(start, start.AddMonths(1), cancellationToken));
    }

    [HttpGet("year")]
    public async Task<ActionResult<IReadOnlyList<RegisterCalculationEntryDto>>> GetYear(
        [FromQuery] int year,
        CancellationToken cancellationToken)
    {
        if (year is < 2000 or > 2100)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: "Некорректный период.");
        }

        var start = new DateOnly(year, 1, 1);
        return Ok(await GetEntriesAsync(start, start.AddYears(1), cancellationToken));
    }

    [HttpGet("range")]
    public async Task<ActionResult<IReadOnlyList<RegisterCalculationEntryDto>>> GetRange(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        if (from > to
            || from.Year is < 2000 or > 2100
            || to.Year is < 2000 or > 2100)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: "Некорректный период.");
        }

        return Ok(await GetEntriesAsync(from, to.AddDays(1), cancellationToken));
    }

    [HttpGet("latest")]
    public async Task<ActionResult> GetLatest(CancellationToken cancellationToken)
    {
        var latest = await _dbContext.Entries
            .AsNoTracking()
            .OrderByDescending(x => x.OperationDate)
            .Select(x => (DateOnly?)x.OperationDate)
            .FirstOrDefaultAsync(cancellationToken);
        return latest.HasValue
            ? Ok(new { year = latest.Value.Year, month = latest.Value.Month })
            : NoContent();
    }

    private async Task<List<RegisterCalculationEntryDto>> GetEntriesAsync(
        DateOnly start,
        DateOnly end,
        CancellationToken cancellationToken) =>
        await _dbContext.Entries
            .AsNoTracking()
            .Where(x => x.OperationDate >= start && x.OperationDate < end)
            .OrderBy(x => x.OperationDate)
            .ThenBy(x => x.SubdivisionName)
            .ThenBy(x => x.ArticleName)
            .Select(x => new RegisterCalculationEntryDto
            {
                SourceDocumentType = x.SourceDocumentType,
                SourceDocumentId = x.SourceDocumentId.ToString(),
                SourceDocumentNumber = x.SourceDocumentNumber,
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName,
                SourceSubdivisionId = x.SourceSubdivisionId,
                SourceSubdivisionName = x.SourceSubdivisionName,
                ArticleId = x.ArticleId,
                ArticleName = x.ArticleName,
                TypeId = x.TypeId,
                IncomeExpenseKindId = x.IncomeExpenseKindId,
                Amount = x.Amount,
                OperationDate = x.OperationDate
            })
            .ToListAsync(cancellationToken);
}
