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
            return BadRequest(new { error = "Некорректный период." });
        }

        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1);
        var entries = await _dbContext.Entries
            .AsNoTracking()
            .Where(x => x.OperationDate >= start && x.OperationDate < end)
            .OrderBy(x => x.SubdivisionName)
            .ThenBy(x => x.ArticleName)
            .Select(x => new RegisterCalculationEntryDto
            {
                SourceDocumentType = x.SourceDocumentType,
                SourceDocumentId = x.SourceDocumentId.ToString(),
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName,
                SourceSubdivisionId = x.SourceSubdivisionId,
                SourceSubdivisionName = x.SourceSubdivisionName,
                ArticleId = x.ArticleId,
                ArticleName = x.ArticleName,
                TypeId = x.TypeId,
                IncomeExpenseKindId = x.IncomeExpenseKindId,
                Amount = x.Amount
            })
            .ToListAsync(cancellationToken);
        return Ok(entries);
    }
}
