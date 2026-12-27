using Economist.Data.Organization;
using Economist.Data.Register;
using Economist.Data.FixedExpenses;
using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess.Entities;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public class UiWorkspacesController : ControllerBase
{
    private readonly IOrganizationDirectoryClient _organizationDirectory;
    private readonly IIncomeExpensesItemService _itemService;
    private readonly IIncomeExpensesInputService _inputService;
    private readonly IIncomeExpensesRegisterClient _registerClient;
    private readonly ISubdivisionTaskPerformanceDocumentService _taskService;
    private readonly IConditionallyFixedExpenseDocumentClient _fixedExpenseClient;

    public UiWorkspacesController(
        IOrganizationDirectoryClient organizationDirectory,
        IIncomeExpensesItemService itemService,
        IIncomeExpensesInputService inputService,
        IIncomeExpensesRegisterClient registerClient,
        ISubdivisionTaskPerformanceDocumentService taskService,
        IConditionallyFixedExpenseDocumentClient fixedExpenseClient)
    {
        _organizationDirectory = organizationDirectory;
        _itemService = itemService;
        _inputService = inputService;
        _registerClient = registerClient;
        _taskService = taskService;
        _fixedExpenseClient = fixedExpenseClient;
    }

    [HttpGet("subdivision-hierarchy")]
    public async Task<IActionResult> GetSubdivisionHierarchy(
        [FromQuery] int? parentId,
        CancellationToken cancellationToken)
    {
        var workspace = await _organizationDirectory.GetSubdivisionWorkspaceAsync(
            parentId,
            cancellationToken);
        return Ok(new
        {
            children = workspace.Children,
            path = workspace.Path,
            all = workspace.All
        });
    }

    [HttpGet("income-expenses-items")]
    public async Task<IActionResult> GetIncomeExpensesItems(
        [FromQuery] int? parentId,
        CancellationToken cancellationToken)
    {
        var all = await _itemService.GetAllAsync(cancellationToken);
        var children = all
            .Where(x => x.ParentId == parentId)
            .OrderBy(x => x.IsFolder ? 0 : 1)
            .ThenBy(x => x.Name)
            .ToList();
        var path = parentId is null
            ? []
            : await _itemService.GetPathAsync(parentId.Value, cancellationToken) ?? [];
        return Ok(new { children, path, all });
    }

    [HttpGet("income-expenses")]
    public async Task<IActionResult> GetIncomeExpenses(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] int? subdivisionId,
        CancellationToken cancellationToken)
    {
        var subdivisions = await GetElementSubdivisionsAsync(cancellationToken);
        var articles = await _itemService.GetAllAsync(cancellationToken);
        var inputs = await _inputService.GetByMonthAsync(
            year,
            month,
            subdivisionId,
            null,
            cancellationToken);
        return Ok(new
        {
            subdivisions,
            incomeArticles = articles.Where(x => !x.IsFolder && x.TypeId == IncomeExpensesTypes.Income),
            expenseArticles = articles.Where(x => !x.IsFolder && x.TypeId == IncomeExpensesTypes.Expenses),
            inputs
        });
    }

    [HttpGet("income-expenses-register")]
    public async Task<IActionResult> GetIncomeExpensesRegister(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] int? subdivisionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var subdivisions = await GetElementSubdivisionsAsync(cancellationToken);
            var entries = await _registerClient.GetByMonthAsync(
                year,
                month,
                subdivisionId,
                cancellationToken);
            return Ok(new { subdivisions, entries });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("subdivision-characteristics")]
    public async Task<IActionResult> GetSubdivisionCharacteristics(
        [FromQuery] DateOnly? asOfDate,
        [FromQuery] int? subdivisionId,
        [FromQuery] int? characteristicId,
        [FromQuery] bool history = false,
        CancellationToken cancellationToken = default)
    {
        var subdivisions = await GetElementSubdivisionsAsync(cancellationToken);
        var characteristics = await _organizationDirectory.GetCharacteristicsAsync(cancellationToken);
        var documents = await _organizationDirectory.GetCharacteristicDocumentsAsync(cancellationToken);
        var registerEntries = await _organizationDirectory.GetCharacteristicRegisterAsync(
            history ? null : asOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            subdivisionId,
            characteristicId,
            cancellationToken);
        return Ok(new
        {
            subdivisions,
            characteristics,
            documents,
            registerEntries
        });
    }

    [HttpGet("subdivision-task-performance")]
    public async Task<IActionResult> GetSubdivisionTaskPerformance(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        var subdivisions = await GetElementSubdivisionsAsync(cancellationToken);
        var recentSubdivisions = await _taskService.GetRecentSubdivisionsAsync(5, cancellationToken);
        var documents = await _taskService.GetByMonthAsync(year, month, cancellationToken);
        return Ok(new { subdivisions, recentSubdivisions, documents });
    }

    [HttpGet("conditionally-fixed-expenses")]
    public async Task<IActionResult> GetConditionallyFixedExpenses(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        var documents = await _fixedExpenseClient.GetByMonthAsync(year, month, cancellationToken);
        return Ok(new { documents });
    }

    [HttpGet("conditionally-fixed-expenses/form")]
    public async Task<IActionResult> GetConditionallyFixedExpenseForm(
        [FromQuery] ulong? id,
        [FromQuery] DateOnly? operationDate,
        CancellationToken cancellationToken)
    {
        var details = id is null
            ? null
            : await _fixedExpenseClient.GetByIdAsync(id.Value, cancellationToken);
        if (id is not null && details is null)
        {
            return NotFound();
        }

        var subdivisions = await GetElementSubdivisionsAsync(cancellationToken);
        var characteristics = await _organizationDirectory.GetCharacteristicsAsync(cancellationToken);
        var items = await _itemService.GetAllAsync(cancellationToken);
        var articleOptions = items
            .Where(x => !x.IsFolder && x.TypeId == IncomeExpensesTypes.Expenses)
            .OrderBy(x => x.Name)
            .Select(x => new ConditionallyFixedExpenseFormOptionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
        var characteristicOptions = characteristics
            .OrderBy(x => x.Name)
            .Select(x => new ConditionallyFixedExpenseFormOptionDto
            {
                Id = x.Id,
                Name = x.Name,
                Unit = x.Unit
            })
            .ToList();
        var subdivisionOptions = subdivisions
            .OrderBy(x => x.Name)
            .Select(x => new ConditionallyFixedExpenseFormOptionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
        var lines = details?.Allocations
            .OrderBy(x => x.SubdivisionName)
            .Select(x => new ConditionallyFixedExpenseFormLineDto
            {
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName
            })
            .ToList() ?? [];

        if (details is not null)
        {
            EnsureOption(articleOptions, details.ArticleId, details.ArticleName);
            EnsureOption(
                characteristicOptions,
                details.CharacteristicId,
                details.CharacteristicName,
                details.CharacteristicUnit);
            foreach (var line in details.Allocations)
            {
                EnsureOption(subdivisionOptions, line.SubdivisionId, line.SubdivisionName);
            }
        }
        else
        {
            var firstArticle = articleOptions.FirstOrDefault();
            var firstCharacteristic = characteristicOptions.FirstOrDefault();
            var firstSubdivision = subdivisionOptions.FirstOrDefault();
            if (firstSubdivision is not null)
            {
                lines.Add(new ConditionallyFixedExpenseFormLineDto
                {
                    SubdivisionId = firstSubdivision.Id,
                    SubdivisionName = firstSubdivision.Name
                });
            }

            return Ok(new ConditionallyFixedExpenseDocumentFormDto
            {
                OperationDate = operationDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
                ArticleId = firstArticle?.Id,
                CharacteristicId = firstCharacteristic?.Id,
                Lines = lines,
                Articles = articleOptions,
                Characteristics = characteristicOptions,
                Subdivisions = subdivisionOptions
            });
        }

        return Ok(new ConditionallyFixedExpenseDocumentFormDto
        {
            Id = details.Id,
            DocumentNumber = details.DocumentNumber,
            OperationDate = details.OperationDate,
            ArticleId = details.ArticleId,
            CharacteristicId = details.CharacteristicId,
            TotalAmount = details.TotalAmount,
            Lines = lines,
            Articles = articleOptions,
            Characteristics = characteristicOptions,
            Subdivisions = subdivisionOptions
        });
    }

    private async Task<IReadOnlyList<OrganizationSubdivision>> GetElementSubdivisionsAsync(
        CancellationToken cancellationToken)
    {
        var subdivisions = await _organizationDirectory.GetAllSubdivisionsAsync(cancellationToken);
        return subdivisions.Where(x => !x.IsFolder).ToList();
    }

    private static void EnsureOption(
        List<ConditionallyFixedExpenseFormOptionDto> options,
        int id,
        string name,
        string? unit = null)
    {
        if (options.All(x => x.Id != id))
        {
            options.Add(new ConditionallyFixedExpenseFormOptionDto
            {
                Id = id,
                Name = name,
                Unit = unit
            });
        }
    }
}
