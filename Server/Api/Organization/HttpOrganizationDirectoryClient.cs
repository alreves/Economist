using System.Net.Http.Json;
using Economist.Data.Organization;

namespace Api.Organization;

public class HttpOrganizationDirectoryClient : IOrganizationDirectoryClient
{
    private readonly HttpClient _httpClient;

    public HttpOrganizationDirectoryClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<OrganizationSubdivision?> GetSubdivisionAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var subdivision = await _httpClient.GetFromJsonAsync<SubdivisionContract>(
            $"api/subdivision/{id}",
            cancellationToken);
        return subdivision is null || subdivision.IsFolder
            ? null
            : new OrganizationSubdivision(subdivision.Id, subdivision.Name, false);
    }

    public async Task<IReadOnlyDictionary<int, OrganizationSubdivision>> GetSubdivisionsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default)
    {
        var subdivisions = await _httpClient.GetFromJsonAsync<List<SubdivisionContract>>(
            "api/subdivision",
            cancellationToken);

        return (subdivisions ?? [])
            .Where(x => ids.Contains(x.Id) && !x.IsFolder)
            .ToDictionary(
                x => x.Id,
                x => new OrganizationSubdivision(x.Id, x.Name, false));
    }

    public async Task<OrganizationCharacteristic?> GetCharacteristicAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var characteristic = await _httpClient.GetFromJsonAsync<CharacteristicContract>(
            $"api/subdivision-characteristics/{id}",
            cancellationToken);
        return characteristic is null
            ? null
            : new OrganizationCharacteristic(
                characteristic.Id,
                characteristic.Name,
                characteristic.Unit);
    }

    public async Task<IReadOnlyDictionary<int, decimal>> GetCharacteristicValuesAsync(
        IReadOnlyCollection<int> subdivisionIds,
        int characteristicId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default)
    {
        var entries = await _httpClient.GetFromJsonAsync<List<CharacteristicValueContract>>(
            $"api/subdivision-characteristic-register?asOfDate={asOfDate:yyyy-MM-dd}&characteristicId={characteristicId}",
            cancellationToken);

        return (entries ?? [])
            .Where(x => subdivisionIds.Contains(x.SubdivisionId))
            .GroupBy(x => x.SubdivisionId)
            .ToDictionary(group => group.Key, group => group.First().Value);
    }

    private sealed class SubdivisionContract
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsFolder { get; set; }
    }

    private sealed class CharacteristicContract
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Unit { get; set; }
    }

    private sealed class CharacteristicValueContract
    {
        public int SubdivisionId { get; set; }

        public decimal Value { get; set; }
    }
}
