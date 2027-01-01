using Economist.Documents;
using ServiceProvision.Api.Models;
using Economist.Organization;

namespace ServiceProvision.Api.Services;

public sealed class SubdivisionServiceProvisionWorkspaceService
    : ISubdivisionServiceProvisionWorkspaceService
{
    private readonly ISubdivisionServiceProvisionDocumentService _documentService;
    private readonly IOrganizationDirectoryClient _organizationDirectory;

    public SubdivisionServiceProvisionWorkspaceService(
        ISubdivisionServiceProvisionDocumentService documentService,
        IOrganizationDirectoryClient organizationDirectory)
    {
        _documentService = documentService;
        _organizationDirectory = organizationDirectory;
    }

    public async Task<SubdivisionServiceProvisionWorkspaceDto> GetByMonthAsync(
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
        return new SubdivisionServiceProvisionWorkspaceDto
        {
            Year = requestedPeriod.Year,
            Month = requestedPeriod.Month,
            PeriodFrom = requestedPeriod,
            PeriodTo = requestedPeriod.AddMonths(1).AddDays(-1),
            Pagination = result.Pagination,
            Documents = result.Items
        };
    }

    public async Task<SubdivisionServiceProvisionWorkspaceDto> GetByPeriodAsync(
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
        return new SubdivisionServiceProvisionWorkspaceDto
        {
            Year = periodFrom.Year,
            Month = periodFrom.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Pagination = result.Pagination,
            Documents = result.Items
        };
    }

    public async Task<SubdivisionServiceProvisionDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? periodMonth,
        CancellationToken cancellationToken = default)
    {
        var details = id is null
            ? null
            : await _documentService.GetDetailsByIdAsync(id.Value, cancellationToken);
        if (id is not null && details is null)
        {
            return null;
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
        var distributionMethods = await _documentService.GetDistributionMethodsAsync(
            cancellationToken);
        var recent = await _documentService.GetRecentSubdivisionsAsync(5, cancellationToken);
        var recipients = details?.Recipients
            .OrderBy(x => x.SubdivisionName)
            .Select(x => new SubdivisionServiceProvisionFormLineDto
            {
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName
            })
            .ToList() ?? [];

        if (details is not null)
        {
            EnsureSubdivision(
                subdivisions,
                details.ExecutorSubdivisionId,
                details.ExecutorSubdivisionName);
            foreach (var recipient in details.Recipients)
            {
                EnsureSubdivision(
                    subdivisions,
                    recipient.SubdivisionId,
                    recipient.SubdivisionName);
            }

            return new SubdivisionServiceProvisionDocumentFormDto
            {
                Id = details.Id,
                DocumentNumber = details.DocumentNumber,
                PeriodMonth = details.PeriodMonth,
                CreatedBy = details.CreatedBy,
                UpdatedBy = details.UpdatedBy,
                ExecutorSubdivisionId = details.ExecutorSubdivisionId,
                DistributionMethodId = details.DistributionMethodId,
                Recipients = recipients,
                Subdivisions = subdivisions,
                DistributionMethods = distributionMethods,
                RecentSubdivisionIds = recent.Select(x => x.Id).ToList()
            };
        }

        var executor = subdivisions.FirstOrDefault();
        var defaultRecipient = subdivisions.FirstOrDefault(x => x.Id != executor?.Id);
        if (defaultRecipient is not null)
        {
            recipients.Add(new SubdivisionServiceProvisionFormLineDto
            {
                SubdivisionId = defaultRecipient.Id,
                SubdivisionName = defaultRecipient.Name
            });
        }

        return new SubdivisionServiceProvisionDocumentFormDto
        {
            PeriodMonth = periodMonth
                ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1),
            ExecutorSubdivisionId = executor?.Id,
            DistributionMethodId = distributionMethods.FirstOrDefault()?.Id,
            Recipients = recipients,
            Subdivisions = subdivisions,
            DistributionMethods = distributionMethods,
            RecentSubdivisionIds = recent.Select(x => x.Id).ToList()
        };
    }

    private static void EnsureSubdivision(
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
