using Economist.Documents;
using Register.Api.Models;
using Register.Api.Organization;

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
        CancellationToken cancellationToken = default)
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
        var entries = await _registerQueryService.GetByMonthAsync(
            requestedPeriod.Year,
            requestedPeriod.Month,
            subdivisionId,
            sortBy,
            sortDirection,
            cancellationToken);
        return new RegisterWorkspaceDto
        {
            Year = requestedPeriod.Year,
            Month = requestedPeriod.Month,
            PeriodFrom = requestedPeriod,
            PeriodTo = requestedPeriod,
            Subdivisions = subdivisions,
            Entries = entries
        };
    }

    public async Task<RegisterWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        var periodFrom = new DateOnly(from.Year, from.Month, 1);
        var periodTo = new DateOnly(to.Year, to.Month, 1);
        var entries = await _registerQueryService.GetByPeriodAsync(
            periodFrom,
            periodTo,
            subdivisionId,
            sortBy,
            sortDirection,
            cancellationToken);
        return new RegisterWorkspaceDto
        {
            Year = periodFrom.Year,
            Month = periodFrom.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Subdivisions = await GetSubdivisionsAsync(cancellationToken),
            Entries = entries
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
