namespace FixedExpenses.Api.Organization;

public sealed record OrganizationSubdivision(int Id, string Name, bool IsFolder);

public sealed record OrganizationCharacteristic(int Id, string Name, string? Unit);

public interface IOrganizationDirectoryClient
{
    Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default);

    Task<OrganizationSubdivision?> GetSubdivisionAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, OrganizationSubdivision>> GetSubdivisionsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default);

    Task<OrganizationCharacteristic?> GetCharacteristicAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationCharacteristic>> GetCharacteristicsAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, decimal>> GetCharacteristicValuesAsync(
        IReadOnlyCollection<int> subdivisionIds,
        int characteristicId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default);
}
