using Economist.Data.Organization;
using Economist.Data.Register;
using Economist.Data.FixedExpenses;
using Economist.Data.Articles;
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
    private readonly IIncomeExpensesItemClient _itemService;
    private readonly IIncomeExpensesInputService _inputService;
    private readonly IIncomeExpensesRegisterClient _registerClient;
    private readonly ISubdivisionTaskPerformanceDocumentService _taskService;
    private readonly IConditionallyFixedExpenseDocumentClient _fixedExpenseClient;

    public UiWorkspacesController(
        IOrganizationDirectoryClient organizationDirectory,
        IIncomeExpensesItemClient itemService,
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

        var subdivisions = await GetElementSubdivisionsAsync(cancellationToken);
        var items = await _itemService.GetAllAsync(cancellationToken);
        var subdivisionOptions = subdivisions
            .OrderBy(x => x.Name)
            .Select(x => new IncomeExpensesInputFormOptionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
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
            EnsureInputOption(articleOptions, details.Lines.Select(x => (x.ArticleId, x.ArticleName)));
            EnsureInputOption(subdivisionOptions, [(details.SubdivisionId, details.SubdivisionName)]);
        }
        else
        {
            var firstArticle = articleOptions.FirstOrDefault();
            if (firstArticle is not null)
            {
                lines.Add(new IncomeExpensesInputFormLineDto
                {
                    ArticleId = firstArticle.Id,
                    ArticleName = firstArticle.Name
                });
            }
        }

        return Ok(new IncomeExpensesInputFormDto
        {
            Id = details?.Id,
            DocumentNumber = details?.DocumentNumber,
            TypeId = resolvedType,
            OperationDate = details?.OperationDate
                ?? operationDate
                ?? DateOnly.FromDateTime(DateTime.UtcNow),
            SubdivisionId = details?.SubdivisionId ?? subdivisionOptions.FirstOrDefault()?.Id,
            CreatedBy = details?.CreatedBy,
            UpdatedBy = details?.UpdatedBy,
            Lines = lines,
            Articles = articleOptions,
            Subdivisions = subdivisionOptions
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

    [HttpGet("subdivision-characteristics/documents/form")]
    public async Task<IActionResult> GetSubdivisionCharacteristicDocumentForm(
        [FromQuery] ulong? id,
        [FromQuery] DateOnly? effectiveDate,
        CancellationToken cancellationToken)
    {
        var details = id is null
            ? null
            : await _organizationDirectory.GetCharacteristicDocumentAsync(id.Value, cancellationToken);
        if (id is not null && details is null)
        {
            return NotFound();
        }

        var subdivisionOptions = (await GetElementSubdivisionsAsync(cancellationToken))
            .OrderBy(x => x.Name)
            .Select(x => new SubdivisionCharacteristicDocumentFormOptionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
        var characteristicOptions = (await _organizationDirectory.GetCharacteristicsAsync(cancellationToken))
            .OrderBy(x => x.Name)
            .Select(x => new SubdivisionCharacteristicDocumentFormOptionDto
            {
                Id = x.Id,
                Name = x.Name,
                Unit = x.Unit
            })
            .ToList();
        var lines = details?.Lines
            .OrderBy(x => x.SubdivisionName)
            .ThenBy(x => x.CharacteristicName)
            .Select(x => new SubdivisionCharacteristicDocumentFormLineDto
            {
                Id = x.Id,
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName,
                CharacteristicId = x.CharacteristicId,
                CharacteristicName = x.CharacteristicName,
                Unit = x.Unit,
                Value = x.Value
            })
            .ToList() ?? [];

        if (details is not null)
        {
            foreach (var line in details.Lines)
            {
                EnsureCharacteristicDocumentOption(
                    subdivisionOptions,
                    line.SubdivisionId,
                    line.SubdivisionName);
                EnsureCharacteristicDocumentOption(
                    characteristicOptions,
                    line.CharacteristicId,
                    line.CharacteristicName,
                    line.Unit);
            }
        }
        else
        {
            var firstSubdivision = subdivisionOptions.FirstOrDefault();
            var firstCharacteristic = characteristicOptions.FirstOrDefault();
            if (firstSubdivision is not null && firstCharacteristic is not null)
            {
                lines.Add(new SubdivisionCharacteristicDocumentFormLineDto
                {
                    SubdivisionId = firstSubdivision.Id,
                    SubdivisionName = firstSubdivision.Name,
                    CharacteristicId = firstCharacteristic.Id,
                    CharacteristicName = firstCharacteristic.Name,
                    Unit = firstCharacteristic.Unit,
                    Value = 0
                });
            }
        }

        return Ok(new SubdivisionCharacteristicDocumentFormDto
        {
            Id = details?.Id,
            DocumentNumber = details?.DocumentNumber,
            EffectiveDate = details?.EffectiveDate
                ?? effectiveDate
                ?? DateOnly.FromDateTime(DateTime.UtcNow),
            CreatedBy = details?.CreatedBy,
            UpdatedBy = details?.UpdatedBy,
            Lines = lines,
            Subdivisions = subdivisionOptions,
            Characteristics = characteristicOptions
        });
    }

    [HttpGet("subdivision-task-performance")]
    public async Task<IActionResult> GetSubdivisionTaskPerformance(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        var documents = await _taskService.GetListByMonthAsync(year, month, cancellationToken);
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

        var subdivisions = (await GetElementSubdivisionsAsync(cancellationToken))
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
            EnsureTaskSubdivision(subdivisions, details.ExecutorSubdivisionId, details.ExecutorSubdivisionName);
            foreach (var recipient in details.Recipients)
            {
                EnsureTaskSubdivision(subdivisions, recipient.SubdivisionId, recipient.SubdivisionName);
            }
        }
        else
        {
            var executor = subdivisions.FirstOrDefault();
            var recipient = subdivisions.FirstOrDefault(x => x.Id != executor?.Id);
            if (recipient is not null)
            {
                recipients.Add(new SubdivisionTaskPerformanceFormLineDto
                {
                    SubdivisionId = recipient.Id,
                    SubdivisionName = recipient.Name
                });
            }

            return Ok(new SubdivisionTaskPerformanceDocumentFormDto
            {
                PeriodMonth = periodMonth ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1),
                ExecutorSubdivisionId = executor?.Id,
                Recipients = recipients,
                Subdivisions = subdivisions,
                RecentSubdivisionIds = recent.Select(x => x.Id).ToList()
            });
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
            CreatedBy = details.CreatedBy,
            UpdatedBy = details.UpdatedBy,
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

    private static void EnsureCharacteristicDocumentOption(
        List<SubdivisionCharacteristicDocumentFormOptionDto> options,
        int id,
        string name,
        string? unit = null)
    {
        if (options.All(x => x.Id != id))
        {
            options.Add(new SubdivisionCharacteristicDocumentFormOptionDto
            {
                Id = id,
                Name = name,
                Unit = unit
            });
        }
    }
}
