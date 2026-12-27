using System.Net.Http.Json;

namespace Register.Api.Organization;

public sealed class HttpOrganizationDirectoryClient : IOrganizationDirectoryClient
{
    private readonly HttpClient _httpClient;

    public HttpOrganizationDirectoryClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<RegisterOrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default)
    {
        var subdivisions = await _httpClient.GetFromJsonAsync<List<SubdivisionContract>>(
            "api/subdivision",
            cancellationToken);
        return (subdivisions ?? [])
            .OrderBy(x => x.Name)
            .Select(x => new RegisterOrganizationSubdivision(x.Id, x.Name, x.IsFolder))
            .ToList();
    }

    private sealed class SubdivisionContract
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsFolder { get; set; }
    }
}
