using Economist.Data.Organization;
using Economist.Data.Register;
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
    private readonly IConditionallyFixedExpenseDocumentService _fixedExpenseService;

    public UiWorkspacesController(
        IOrganizationDirectoryClient organizationDirectory,
        IIncomeExpensesItemService itemService,
        IIncomeExpensesInputService inputService,
        IIncomeExpensesRegisterClient registerClient,
        ISubdivisionTaskPerformanceDocumentService taskService,
        IConditionallyFixedExpenseDocumentService fixedExpenseService)
    {
        _organizationDirectory = organizationDirectory;
        _itemService = itemService;
        _inputService = inputService;
        _registerClient = registerClient;
        _taskService = taskService;
        _fixedExpenseService = fixedExpenseService;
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
        var subdivisions = await GetElementSubdivisionsAsync(cancellationToken);
        var characteristics = await _organizationDirectory.GetCharacteristicsAsync(cancellationToken);
        var articles = await _itemService.GetAllAsync(cancellationToken);
        var documents = await _fixedExpenseService.GetByMonthAsync(year, month, cancellationToken);
        return Ok(new
        {
            subdivisions,
            characteristics,
            expenseArticles = articles.Where(x =>
                !x.IsFolder && x.TypeId == IncomeExpensesTypes.Expenses),
            documents
        });
    }

    private async Task<IReadOnlyList<OrganizationSubdivision>> GetElementSubdivisionsAsync(
        CancellationToken cancellationToken)
    {
        var subdivisions = await _organizationDirectory.GetAllSubdivisionsAsync(cancellationToken);
        return subdivisions.Where(x => !x.IsFolder).ToList();
    }
}
