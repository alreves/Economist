using System.Net;
using System.Net.Http.Json;

namespace FixedExpenses.Api.Organization;

public sealed class HttpOrganizationDirectoryClient : IOrganizationDirectoryClient
{
    private readonly HttpClient _httpClient;

    public HttpOrganizationDirectoryClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default)
    {
        var subdivisions = await _httpClient.GetFromJsonAsync<List<SubdivisionContract>>(
            "api/subdivision",
            cancellationToken);
        return (subdivisions ?? [])
            .OrderBy(x => x.Name)
            .Select(x => new OrganizationSubdivision(x.Id, x.Name, x.IsFolder))
            .ToList();
    }

    public async Task<OrganizationSubdivision?> GetSubdivisionAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync($"api/subdivision/{id}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var subdivision = await response.Content.ReadFromJsonAsync<SubdivisionContract>(cancellationToken);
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
        using var response = await _httpClient.GetAsync(
            $"api/subdivision-characteristics/{id}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var characteristic = await response.Content.ReadFromJsonAsync<CharacteristicContract>(
            cancellationToken);
        return characteristic is null
            ? null
            : new OrganizationCharacteristic(
                characteristic.Id,
                characteristic.Name,
                characteristic.Unit);
    }

    public async Task<IReadOnlyList<OrganizationCharacteristic>> GetCharacteristicsAsync(
        CancellationToken cancellationToken = default)
    {
        var characteristics = await _httpClient.GetFromJsonAsync<List<CharacteristicContract>>(
            "api/subdivision-characteristics",
            cancellationToken);
        return (characteristics ?? [])
            .OrderBy(x => x.Name)
            .Select(x => new OrganizationCharacteristic(x.Id, x.Name, x.Unit))
            .ToList();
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
