namespace ActualServiceQuantities.Api.Organization;

public sealed record OrganizationSubdivision(int Id, string Name, bool IsFolder);

public interface IOrganizationDirectoryClient
{
    Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, OrganizationSubdivision>> GetSubdivisionsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default);
}
