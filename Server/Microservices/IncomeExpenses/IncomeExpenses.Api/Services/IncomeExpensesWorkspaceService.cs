using Economist.Articles;
using Economist.Documents;
using Economist.Organization;
using IncomeExpenses.Api.Models;
using IncomeExpenses.DataAccess.Entities;

namespace IncomeExpenses.Api.Services;

public sealed class IncomeExpensesWorkspaceService : IIncomeExpensesWorkspaceService
{
    private readonly IIncomeExpensesInputService _inputService;
    private readonly IOrganizationDirectoryClient _organizationDirectory;
    private readonly IArticlesDirectoryClient _articleClient;

    public IncomeExpensesWorkspaceService(
        IIncomeExpensesInputService inputService,
        IOrganizationDirectoryClient organizationDirectory,
        IArticlesDirectoryClient articleClient)
    {
        _inputService = inputService;
        _organizationDirectory = organizationDirectory;
        _articleClient = articleClient;
    }

    public async Task<IncomeExpensesWorkspaceDto> GetByMonthAsync(
        int? year,
        int? month,
        int? subdivisionId,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null,
        IncomeExpensesTypes? typeId = null)
    {
        var requestedPeriod = year.HasValue && month.HasValue
            ? new DateOnly(year.Value, month.Value, 1)
            : await _inputService.GetLatestPeriodMonthAsync(cancellationToken)
                ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var result = await _inputService.GetListByMonthPageAsync(
            requestedPeriod.Year,
            requestedPeriod.Month,
            subdivisionId,
            typeId,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
        var periodTo = requestedPeriod.AddMonths(1).AddDays(-1);
        var counts = await _inputService.GetTypeCountsByPeriodAsync(
            requestedPeriod,
            periodTo,
            subdivisionId,
            cancellationToken);
        var subdivisions = await GetSubdivisionOptionsAsync(cancellationToken);
        return new IncomeExpensesWorkspaceDto
        {
            Year = requestedPeriod.Year,
            Month = requestedPeriod.Month,
            PeriodFrom = requestedPeriod,
            PeriodTo = periodTo,
            Pagination = result.Pagination,
            IncomeCount = counts.IncomeCount,
            ExpenseCount = counts.ExpenseCount,
            Inputs = result.Items,
            Subdivisions = subdivisions
        };
    }

    public async Task<IncomeExpensesWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null,
        IncomeExpensesTypes? typeId = null)
    {
        var periodFrom = from;
        var periodTo = to;
        var result = await _inputService.GetListByPeriodPageAsync(
            periodFrom,
            periodTo,
            subdivisionId,
            typeId,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
        var counts = await _inputService.GetTypeCountsByPeriodAsync(
            periodFrom,
            periodTo,
            subdivisionId,
            cancellationToken);
        return new IncomeExpensesWorkspaceDto
        {
            Year = periodFrom.Year,
            Month = periodFrom.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Pagination = result.Pagination,
            IncomeCount = counts.IncomeCount,
            ExpenseCount = counts.ExpenseCount,
            Inputs = result.Items,
            Subdivisions = await GetSubdivisionOptionsAsync(cancellationToken)
        };
    }

    public async Task<IncomeExpensesInputFormDto?> GetFormAsync(
        ulong? id,
        IncomeExpensesTypes? typeId,
        DateOnly? operationDate,
        CancellationToken cancellationToken = default)
    {
        var details = id is null
            ? null
            : await _inputService.GetDetailsByIdAsync(id.Value, cancellationToken);
        if (id is not null && details is null)
        {
            return null;
        }

        var resolvedType = details?.TypeId ?? typeId ?? IncomeExpensesTypes.Income;
        if (!Enum.IsDefined(resolvedType))
        {
            throw new ArgumentException("Вид документа ввода указан неверно.", nameof(typeId));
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
        var articleOptions = (await _articleClient.GetAllAsync(cancellationToken))
            .Where(x => !x.IsFolder && x.TypeId == (int)resolvedType)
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
            EnsureOption(
                articleOptions,
                details.Lines.Select(x => (x.ArticleId, x.ArticleName)));
            EnsureOption(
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

        return new IncomeExpensesInputFormDto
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
        };
    }

    private static void EnsureOption(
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

    private async Task<List<IncomeExpensesInputFormOptionDto>> GetSubdivisionOptionsAsync(
        CancellationToken cancellationToken) =>
        (await _organizationDirectory.GetAllSubdivisionsAsync(cancellationToken))
            .Where(x => !x.IsFolder)
            .OrderBy(x => x.Name)
            .Select(x => new IncomeExpensesInputFormOptionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
}
