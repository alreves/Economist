using System.Net;
using System.Net.Http.Json;

namespace IncomeExpenses.Api.Clients;

public sealed class HttpOrganizationDirectoryClient : IOrganizationDirectoryClient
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

    private sealed class SubdivisionContract
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsFolder { get; set; }
    }
}
