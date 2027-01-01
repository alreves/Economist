using Economist.Documents;
using System.Globalization;
using ActualServiceQuantities.Api.Models;
using Economist.Organization;

namespace ActualServiceQuantities.Api.Services;

public sealed class ActualServiceQuantityWorkspaceService
    : IActualServiceQuantityWorkspaceService
{
    private readonly IActualServiceQuantityDocumentService _documentService;
    private readonly IProvidedServiceService _providedServiceService;
    private readonly IOrganizationDirectoryClient _organizationDirectory;

    public ActualServiceQuantityWorkspaceService(
        IActualServiceQuantityDocumentService documentService,
        IProvidedServiceService providedServiceService,
        IOrganizationDirectoryClient organizationDirectory)
    {
        _documentService = documentService;
        _providedServiceService = providedServiceService;
        _organizationDirectory = organizationDirectory;
    }

    public async Task<ActualServiceQuantitiesWorkspaceDto> GetByMonthAsync(
        int? year,
        int? month,
        int? serviceParentId,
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
        return new ActualServiceQuantitiesWorkspaceDto
        {
            Year = requestedPeriod.Year,
            Month = requestedPeriod.Month,
            PeriodFrom = requestedPeriod,
            PeriodTo = requestedPeriod.AddMonths(1).AddDays(-1),
            Pagination = result.Pagination,
            Documents = result.Items,
            Services = await GetServicesWorkspaceAsync(serviceParentId, cancellationToken)
        };
    }

    public async Task<ActualServiceQuantitiesWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? serviceParentId,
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
        return new ActualServiceQuantitiesWorkspaceDto
        {
            Year = periodFrom.Year,
            Month = periodFrom.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Pagination = result.Pagination,
            Documents = result.Items,
            Services = await GetServicesWorkspaceAsync(serviceParentId, cancellationToken)
        };
    }

    private async Task<ProvidedServicesWorkspaceDto> GetServicesWorkspaceAsync(
        int? serviceParentId,
        CancellationToken cancellationToken)
    {
        var allServices = await _providedServiceService.GetAllAsync(cancellationToken);
        var children = allServices
            .Where(x => x.ParentId == serviceParentId)
            .OrderByDescending(x => x.IsFolder)
            .ThenBy(x => x.Name)
            .ToList();
        var path = serviceParentId is null
            ? []
            : await _providedServiceService.GetPathAsync(
                serviceParentId.Value,
                cancellationToken) ?? [];
        return new ProvidedServicesWorkspaceDto
        {
            Children = children,
            Path = path,
            All = allServices
        };
    }

    public async Task<ActualServiceQuantityDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? periodMonth,
        CancellationToken cancellationToken = default)
    {
        var details = id is null
            ? null
            : await _documentService.GetByIdAsync(id.Value, cancellationToken);
        if (id is not null && details is null)
        {
            return null;
        }

        var subdivisions = (await _organizationDirectory.GetAllSubdivisionsAsync(
                cancellationToken))
            .Where(x => !x.IsFolder)
            .OrderBy(x => x.Name)
            .Select(x => new SubdivisionOptionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
        var allServices = await _providedServiceService.GetAllAsync(cancellationToken);
        var services = BuildServiceOptions(allServices);
        var recent = await _documentService.GetRecentSubdivisionsAsync(5, cancellationToken);
        var lines = details?.Lines
            .OrderBy(x => x.RecipientSubdivisionName)
            .Select(x => new ActualServiceQuantityFormLineDto
            {
                RecipientSubdivisionId = x.RecipientSubdivisionId,
                RecipientSubdivisionName = x.RecipientSubdivisionName,
                Quantity = x.Quantity
            })
            .ToList() ?? [];

        if (details is not null)
        {
            EnsureSubdivision(
                subdivisions,
                details.SourceSubdivisionId,
                details.SourceSubdivisionName);
            foreach (var line in details.Lines)
            {
                EnsureSubdivision(
                    subdivisions,
                    line.RecipientSubdivisionId,
                    line.RecipientSubdivisionName);
            }

            EnsureService(services, details.ProvidedServiceId, details.ProvidedServiceName);
            return new ActualServiceQuantityDocumentFormDto
            {
                Id = details.Id,
                DocumentNumber = details.DocumentNumber,
                PeriodMonth = details.PeriodMonth,
                CreatedBy = details.CreatedBy,
                UpdatedBy = details.UpdatedBy,
                SourceSubdivisionId = details.SourceSubdivisionId,
                ProvidedServiceId = details.ProvidedServiceId,
                Lines = lines,
                Subdivisions = subdivisions,
                Services = services,
                RecentSubdivisionIds = recent.Select(x => x.Id).ToList()
            };
        }

        var source = subdivisions.FirstOrDefault();
        var recipient = subdivisions.FirstOrDefault(x => x.Id != source?.Id);
        if (recipient is not null)
        {
            lines.Add(new ActualServiceQuantityFormLineDto
            {
                RecipientSubdivisionId = recipient.Id,
                RecipientSubdivisionName = recipient.Name,
                Quantity = 1
            });
        }

        return new ActualServiceQuantityDocumentFormDto
        {
            PeriodMonth = periodMonth
                ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1),
            SourceSubdivisionId = source?.Id,
            ProvidedServiceId = services.FirstOrDefault()?.Id,
            Lines = lines,
            Subdivisions = subdivisions,
            Services = services,
            RecentSubdivisionIds = recent.Select(x => x.Id).ToList()
        };
    }

    private static List<ProvidedServiceOptionDto> BuildServiceOptions(
        IReadOnlyList<ProvidedServiceDto> allServices)
    {
        var byId = allServices.ToDictionary(x => x.Id);
        return allServices
            .Where(x => !x.IsFolder)
            .Select(x => new ProvidedServiceOptionDto
            {
                Id = x.Id,
                Name = x.Name,
                FullPath = BuildPath(x, byId)
            })
            .OrderBy(x => x.FullPath, StringComparer.Create(new CultureInfo("ru-RU"), false))
            .ToList();
    }

    private static string BuildPath(
        ProvidedServiceDto item,
        IReadOnlyDictionary<int, ProvidedServiceDto> byId)
    {
        var parts = new List<string>();
        var visited = new HashSet<int>();
        ProvidedServiceDto? current = item;
        while (current is not null && visited.Add(current.Id))
        {
            parts.Add(current.Name);
            current = current.ParentId is int parentId && byId.TryGetValue(parentId, out var parent)
                ? parent
                : null;
        }

        parts.Reverse();
        return string.Join(" / ", parts);
    }

    private static void EnsureSubdivision(
        List<SubdivisionOptionDto> subdivisions,
        int id,
        string name)
    {
        if (subdivisions.All(x => x.Id != id))
        {
            subdivisions.Add(new SubdivisionOptionDto
            {
                Id = id,
                Name = name
            });
        }
    }

    private static void EnsureService(
        List<ProvidedServiceOptionDto> services,
        int id,
        string name)
    {
        if (services.All(x => x.Id != id))
        {
            services.Add(new ProvidedServiceOptionDto
            {
                Id = id,
                Name = name,
                FullPath = name
            });
        }
    }
}
