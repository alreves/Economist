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
        int year,
        int month,
        int? subdivisionId,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new ArgumentException("Некорректный период.");
        }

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
            year,
            month,
            subdivisionId,
            sortBy,
            sortDirection,
            cancellationToken);
        return new RegisterWorkspaceDto
        {
            Subdivisions = subdivisions,
            Entries = entries
        };
    }
}
