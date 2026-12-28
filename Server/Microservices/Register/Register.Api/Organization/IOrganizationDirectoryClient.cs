namespace Register.Api.Organization;

public sealed record RegisterOrganizationSubdivision(int Id, string Name, bool IsFolder);

public interface IOrganizationDirectoryClient
{
    Task<IReadOnlyList<RegisterOrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default);
}
