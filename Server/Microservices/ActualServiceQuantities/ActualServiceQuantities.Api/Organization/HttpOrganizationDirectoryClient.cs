using System.Net.Http.Json;

namespace ActualServiceQuantities.Api.Organization;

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

    public async Task<IReadOnlyDictionary<int, OrganizationSubdivision>> GetSubdivisionsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default) =>
        (await GetAllSubdivisionsAsync(cancellationToken))
            .Where(x => ids.Contains(x.Id) && !x.IsFolder)
            .ToDictionary(x => x.Id);

    private sealed class SubdivisionContract
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsFolder { get; set; }
    }
}
