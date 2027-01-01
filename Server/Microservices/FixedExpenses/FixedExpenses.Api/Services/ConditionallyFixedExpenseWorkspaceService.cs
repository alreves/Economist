using Economist.Articles;
using Economist.Documents;
using FixedExpenses.Api.Models;
using Economist.Organization;

namespace FixedExpenses.Api.Services;

public sealed class ConditionallyFixedExpenseWorkspaceService
    : IConditionallyFixedExpenseWorkspaceService
{
    private const int ExpenseArticleTypeId = 2;

    private readonly IConditionallyFixedExpenseDocumentService _documentService;
    private readonly IOrganizationDirectoryClient _organizationDirectory;
    private readonly IArticlesDirectoryClient _articleClient;

    public ConditionallyFixedExpenseWorkspaceService(
        IConditionallyFixedExpenseDocumentService documentService,
        IOrganizationDirectoryClient organizationDirectory,
        IArticlesDirectoryClient articleClient)
    {
        _documentService = documentService;
        _organizationDirectory = organizationDirectory;
        _articleClient = articleClient;
    }

    public async Task<ConditionallyFixedExpenseWorkspaceDto> GetByMonthAsync(
        int? year,
        int? month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        var requestedPeriod = year.HasValue && month.HasValue
            ? new DateOnly(year.Value, month.Value, 1)
            : await _documentService.GetLatestPeriodMonthAsync(cancellationToken)
                ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var result = await _documentService.GetPageByMonthAsync(
            requestedPeriod.Year,
            requestedPeriod.Month,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
        return new ConditionallyFixedExpenseWorkspaceDto
        {
            Year = requestedPeriod.Year,
            Month = requestedPeriod.Month,
            PeriodFrom = requestedPeriod,
            PeriodTo = requestedPeriod.AddMonths(1).AddDays(-1),
            Pagination = result.Pagination,
            Documents = result.Items
        };
    }

    public async Task<ConditionallyFixedExpenseWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        var periodFrom = from;
        var periodTo = to;
        var result = await _documentService.GetPageByPeriodAsync(
            periodFrom,
            periodTo,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
        return new ConditionallyFixedExpenseWorkspaceDto
        {
            Year = periodFrom.Year,
            Month = periodFrom.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Pagination = result.Pagination,
            Documents = result.Items
        };
    }

    public async Task<ConditionallyFixedExpenseDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? operationDate,
        CancellationToken cancellationToken = default)
    {
        var details = id is null
            ? null
            : await _documentService.GetByIdAsync(id.Value, cancellationToken);
        if (id is not null && details is null)
        {
            return null;
        }

        var subdivisions = await _organizationDirectory.GetAllSubdivisionsAsync(
            cancellationToken);
        var characteristics = await _organizationDirectory.GetCharacteristicsAsync(
            cancellationToken);
        var articles = await _articleClient.GetAllAsync(cancellationToken);

        var articleOptions = articles
            .Where(x => !x.IsFolder && x.TypeId == ExpenseArticleTypeId)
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
            .Where(x => !x.IsFolder)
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
            foreach (var allocation in details.Allocations)
            {
                EnsureOption(subdivisionOptions, allocation.SubdivisionId, allocation.SubdivisionName);
            }

            return new ConditionallyFixedExpenseDocumentFormDto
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
            };
        }

        if (subdivisionOptions.FirstOrDefault() is { } firstSubdivision)
        {
            lines.Add(new ConditionallyFixedExpenseFormLineDto
            {
                SubdivisionId = firstSubdivision.Id,
                SubdivisionName = firstSubdivision.Name
            });
        }

        return new ConditionallyFixedExpenseDocumentFormDto
        {
            OperationDate = operationDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            ArticleId = articleOptions.FirstOrDefault()?.Id,
            CharacteristicId = characteristicOptions.FirstOrDefault()?.Id,
            Lines = lines,
            Articles = articleOptions,
            Characteristics = characteristicOptions,
            Subdivisions = subdivisionOptions
        };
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
