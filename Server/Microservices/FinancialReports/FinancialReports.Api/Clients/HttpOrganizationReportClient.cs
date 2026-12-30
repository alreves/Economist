using System.Globalization;
using System.Net.Http.Json;

namespace FinancialReports.Api.Clients;

public sealed class HttpOrganizationReportClient : IOrganizationReportClient
{
    private readonly HttpClient _httpClient;

    public HttpOrganizationReportClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<OrganizationNode>> GetHierarchyAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<SubdivisionContract>>(
            "api/subdivision",
            cancellationToken);
        return (items ?? [])
            .Select(item => new OrganizationNode(
                item.Id,
                item.Name ?? string.Empty,
                item.IsFolder,
                item.ParentId))
            .ToList();
    }

    public async Task<IReadOnlyList<SubdivisionCharacteristicDefinition>> GetCharacteristicsAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<CharacteristicContract>>(
            "api/subdivision-characteristics",
            cancellationToken);
        return (items ?? [])
            .Select(item => new SubdivisionCharacteristicDefinition(
                item.Id,
                item.Name ?? string.Empty,
                item.Unit))
            .ToList();
    }

    public async Task<IReadOnlyList<SubdivisionCharacteristicValue>> GetCharacteristicValuesAsync(
        DateOnly asOfDate,
        CancellationToken cancellationToken = default)
    {
        var date = asOfDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var items = await _httpClient.GetFromJsonAsync<List<CharacteristicValueContract>>(
            $"api/subdivision-characteristic-register?asOfDate={date}",
            cancellationToken);
        return (items ?? [])
            .Select(item => new SubdivisionCharacteristicValue(
                item.SubdivisionId,
                item.CharacteristicId))
            .ToList();
    }

    private sealed class SubdivisionContract
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public bool IsFolder { get; set; }

        public int? ParentId { get; set; }
    }

    private sealed class CharacteristicContract
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public string? Unit { get; set; }
    }

    private sealed class CharacteristicValueContract
    {
        public int SubdivisionId { get; set; }

        public int CharacteristicId { get; set; }
    }
}
