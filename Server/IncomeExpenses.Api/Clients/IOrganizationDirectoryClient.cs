namespace IncomeExpenses.Api.Clients;

public sealed record OrganizationSubdivision(int Id, string Name, bool IsFolder);

public interface IOrganizationDirectoryClient
{
    Task<OrganizationSubdivision?> GetSubdivisionAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default);
}
