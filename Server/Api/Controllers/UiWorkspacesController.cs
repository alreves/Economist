using Economist.Data.Articles;
using Economist.Data.Models;
using Economist.Data.Organization;
using Economist.Data.Services;
using Economist.DataAccess.Entities;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public class UiWorkspacesController : ControllerBase
{
    private readonly IOrganizationDirectoryClient _organizationDirectory;
    private readonly IIncomeExpensesItemClient _itemService;
    private readonly IIncomeExpensesInputService _inputService;

    public UiWorkspacesController(
        IOrganizationDirectoryClient organizationDirectory,
        IIncomeExpensesItemClient itemService,
        IIncomeExpensesInputService inputService)
    {
        _organizationDirectory = organizationDirectory;
        _itemService = itemService;
        _inputService = inputService;
    }

    [HttpGet("income-expenses")]
    public async Task<IActionResult> GetIncomeExpenses(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] int? subdivisionId,
        CancellationToken cancellationToken)
    {
        var inputs = await _inputService.GetListByMonthAsync(
            year,
            month,
            subdivisionId,
            null,
            cancellationToken);
        return Ok(new { inputs });
    }

    [HttpGet("income-expenses/form")]
    public async Task<IActionResult> GetIncomeExpensesForm(
        [FromQuery] ulong? id,
        [FromQuery] IncomeExpensesTypes? typeId,
        [FromQuery] DateOnly? operationDate,
        CancellationToken cancellationToken)
    {
        var details = id is null
            ? null
            : await _inputService.GetDetailsByIdAsync(id.Value, cancellationToken);
        if (id is not null && details is null)
        {
            return NotFound();
        }

        var resolvedType = details?.TypeId ?? typeId ?? IncomeExpensesTypes.Income;
        if (!Enum.IsDefined(resolvedType))
        {
            return BadRequest(new { error = "Вид документа ввода указан неверно." });
        }

        var subdivisions = (await _organizationDirectory.GetAllSubdivisionsAsync(
                cancellationToken))
            .Where(x => !x.IsFolder)
            .OrderBy(x => x.Name)
            .Select(x => new IncomeExpensesInputFormOptionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
        var items = await _itemService.GetAllAsync(cancellationToken);
        var articleOptions = items
            .Where(x => !x.IsFolder && x.TypeId == resolvedType)
            .OrderBy(x => x.Name)
            .Select(x => new IncomeExpensesInputFormOptionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
        var lines = details?.Lines
            .Select(x => new IncomeExpensesInputFormLineDto
            {
                Id = x.Id,
                ArticleId = x.ArticleId,
                ArticleName = x.ArticleName,
                Amount = x.Amount
            })
            .ToList() ?? [];

        if (details is not null)
        {
            EnsureInputOption(
                articleOptions,
                details.Lines.Select(x => (x.ArticleId, x.ArticleName)));
            EnsureInputOption(
                subdivisions,
                [(details.SubdivisionId, details.SubdivisionName)]);
        }
        else if (articleOptions.FirstOrDefault() is { } firstArticle)
        {
            lines.Add(new IncomeExpensesInputFormLineDto
            {
                ArticleId = firstArticle.Id,
                ArticleName = firstArticle.Name
            });
        }

        return Ok(new IncomeExpensesInputFormDto
        {
            Id = details?.Id,
            DocumentNumber = details?.DocumentNumber,
            TypeId = resolvedType,
            OperationDate = details?.OperationDate
                ?? operationDate
                ?? DateOnly.FromDateTime(DateTime.UtcNow),
            SubdivisionId = details?.SubdivisionId ?? subdivisions.FirstOrDefault()?.Id,
            CreatedBy = details?.CreatedBy,
            UpdatedBy = details?.UpdatedBy,
            Lines = lines,
            Articles = articleOptions,
            Subdivisions = subdivisions
        });
    }

    private static void EnsureInputOption(
        List<IncomeExpensesInputFormOptionDto> options,
        IEnumerable<(int Id, string Name)> required)
    {
        foreach (var item in required)
        {
            if (options.All(x => x.Id != item.Id))
            {
                options.Add(new IncomeExpensesInputFormOptionDto
                {
                    Id = item.Id,
                    Name = item.Name
                });
            }
        }
    }
}
