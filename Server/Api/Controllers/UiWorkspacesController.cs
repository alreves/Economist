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
    private readonly ISubdivisionTaskPerformanceDocumentService _taskService;

    public UiWorkspacesController(
        IOrganizationDirectoryClient organizationDirectory,
        IIncomeExpensesItemClient itemService,
        IIncomeExpensesInputService inputService,
        ISubdivisionTaskPerformanceDocumentService taskService)
    {
        _organizationDirectory = organizationDirectory;
        _itemService = itemService;
        _inputService = inputService;
        _taskService = taskService;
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

    [HttpGet("subdivision-task-performance")]
    public async Task<IActionResult> GetSubdivisionTaskPerformance(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        var documents = await _taskService.GetListByMonthAsync(
            year,
            month,
            cancellationToken);
        return Ok(new { documents });
    }

    [HttpGet("subdivision-task-performance/form")]
    public async Task<IActionResult> GetSubdivisionTaskPerformanceForm(
        [FromQuery] ulong? id,
        [FromQuery] DateOnly? periodMonth,
        CancellationToken cancellationToken)
    {
        var details = id is null
            ? null
            : await _taskService.GetDetailsByIdAsync(id.Value, cancellationToken);
        if (id is not null && details is null)
        {
            return NotFound();
        }

        var subdivisions = (await _organizationDirectory.GetAllSubdivisionsAsync(
                cancellationToken))
            .Where(x => !x.IsFolder)
            .OrderBy(x => x.Name)
            .Select(x => new SubdivisionDto
            {
                Id = x.Id,
                Name = x.Name,
                IsFolder = false
            })
            .ToList();
        var recent = await _taskService.GetRecentSubdivisionsAsync(5, cancellationToken);
        var recipients = details?.Recipients
            .OrderBy(x => x.SubdivisionName)
            .Select(x => new SubdivisionTaskPerformanceFormLineDto
            {
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName
            })
            .ToList() ?? [];

        if (details is not null)
        {
            EnsureTaskSubdivision(
                subdivisions,
                details.ExecutorSubdivisionId,
                details.ExecutorSubdivisionName);
            foreach (var recipient in details.Recipients)
            {
                EnsureTaskSubdivision(
                    subdivisions,
                    recipient.SubdivisionId,
                    recipient.SubdivisionName);
            }

            return Ok(new SubdivisionTaskPerformanceDocumentFormDto
            {
                Id = details.Id,
                DocumentNumber = details.DocumentNumber,
                PeriodMonth = details.PeriodMonth,
                CreatedBy = details.CreatedBy,
                UpdatedBy = details.UpdatedBy,
                ExecutorSubdivisionId = details.ExecutorSubdivisionId,
                Recipients = recipients,
                Subdivisions = subdivisions,
                RecentSubdivisionIds = recent.Select(x => x.Id).ToList()
            });
        }

        var executor = subdivisions.FirstOrDefault();
        var defaultRecipient = subdivisions.FirstOrDefault(x => x.Id != executor?.Id);
        if (defaultRecipient is not null)
        {
            recipients.Add(new SubdivisionTaskPerformanceFormLineDto
            {
                SubdivisionId = defaultRecipient.Id,
                SubdivisionName = defaultRecipient.Name
            });
        }

        return Ok(new SubdivisionTaskPerformanceDocumentFormDto
        {
            PeriodMonth = periodMonth
                ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1),
            ExecutorSubdivisionId = executor?.Id,
            Recipients = recipients,
            Subdivisions = subdivisions,
            RecentSubdivisionIds = recent.Select(x => x.Id).ToList()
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

    private static void EnsureTaskSubdivision(
        List<SubdivisionDto> subdivisions,
        int id,
        string name)
    {
        if (subdivisions.All(x => x.Id != id))
        {
            subdivisions.Add(new SubdivisionDto
            {
                Id = id,
                Name = name,
                IsFolder = false
            });
        }
    }
}
