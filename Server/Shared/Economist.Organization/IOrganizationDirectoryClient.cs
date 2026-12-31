namespace Economist.Organization;

public sealed record OrganizationSubdivision(int Id, string Name, bool IsFolder);

public sealed record OrganizationCharacteristic(int Id, string Name, string? Unit);

public interface IOrganizationDirectoryClient
{
    Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default);

    async Task<OrganizationSubdivision?> GetSubdivisionAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        (await GetAllSubdivisionsAsync(cancellationToken))
            .FirstOrDefault(x => x.Id == id && !x.IsFolder);

    async Task<IReadOnlyDictionary<int, OrganizationSubdivision>> GetSubdivisionsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default) =>
        (await GetAllSubdivisionsAsync(cancellationToken))
            .Where(x => ids.Contains(x.Id) && !x.IsFolder)
            .ToDictionary(x => x.Id);

    Task<OrganizationCharacteristic?> GetCharacteristicAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<OrganizationCharacteristic?>(null);

    Task<IReadOnlyList<OrganizationCharacteristic>> GetCharacteristicsAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OrganizationCharacteristic>>([]);

    Task<IReadOnlyDictionary<int, decimal>> GetCharacteristicValuesAsync(
        IReadOnlyCollection<int> subdivisionIds,
        int characteristicId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(
            "Organization characteristics are not configured for this client.");
}
