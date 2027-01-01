using Economist.Documents;
using Register.Api.Models;
using Economist.Organization;

namespace Register.Api.Services;

public sealed class RegisterWorkspaceService
{
    private readonly RegisterQueryService _registerQueryService;
    private readonly IOrganizationDirectoryClient _organizationDirectory;

    public RegisterWorkspaceService(
        RegisterQueryService registerQueryService,
        IOrganizationDirectoryClient organizationDirectory)
    {
        _registerQueryService = registerQueryService;
        _organizationDirectory = organizationDirectory;
    }

    public async Task<RegisterWorkspaceDto> GetByMonthAsync(
        int? year,
        int? month,
        int? subdivisionId,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        if ((year.HasValue && year.Value is < 2000 or > 2100)
            || (month.HasValue && month.Value is < 1 or > 12))
        {
            throw new ArgumentException("Некорректный период.");
        }

        var requestedPeriod = year.HasValue && month.HasValue
            ? new DateOnly(year.Value, month.Value, 1)
            : await _registerQueryService.GetLatestPeriodMonthAsync(cancellationToken)
                ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var subdivisions = (await _organizationDirectory.GetAllSubdivisionsAsync(
                cancellationToken))
            .Where(x => !x.IsFolder)
            .OrderBy(x => x.Name)
            .Select(x => new RegisterWorkspaceSubdivisionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
        var result = await _registerQueryService.GetPageByMonthAsync(
            requestedPeriod.Year,
            requestedPeriod.Month,
            subdivisionId,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
        var periodFrom = requestedPeriod;
        var periodTo = requestedPeriod.AddMonths(1).AddDays(-1);
        return new RegisterWorkspaceDto
        {
            Year = requestedPeriod.Year,
            Month = requestedPeriod.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Pagination = result.Pagination,
            Summary = await _registerQueryService.GetSummaryAsync(
                periodFrom,
                periodTo,
                subdivisionId,
                cancellationToken),
            Subdivisions = subdivisions,
            Entries = result.Items
        };
    }

    public async Task<RegisterWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        var periodFrom = from;
        var periodTo = to;
        var result = await _registerQueryService.GetPageByPeriodAsync(
            periodFrom,
            periodTo,
            subdivisionId,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
        return new RegisterWorkspaceDto
        {
            Year = periodFrom.Year,
            Month = periodFrom.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Pagination = result.Pagination,
            Summary = await _registerQueryService.GetSummaryAsync(
                periodFrom,
                periodTo,
                subdivisionId,
                cancellationToken),
            Subdivisions = await GetSubdivisionsAsync(cancellationToken),
            Entries = result.Items
        };
    }

    private async Task<List<RegisterWorkspaceSubdivisionDto>> GetSubdivisionsAsync(
        CancellationToken cancellationToken) =>
        (await _organizationDirectory.GetAllSubdivisionsAsync(cancellationToken))
            .Where(x => !x.IsFolder)
            .OrderBy(x => x.Name)
            .Select(x => new RegisterWorkspaceSubdivisionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
}
