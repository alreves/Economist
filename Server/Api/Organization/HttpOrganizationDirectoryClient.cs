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
            : Map(subdivision);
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
                x => Map(x));
    }

    public async Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default)
    {
        var subdivisions = await _httpClient.GetFromJsonAsync<List<SubdivisionContract>>(
            "api/subdivision",
            cancellationToken);
        return (subdivisions ?? [])
            .OrderBy(x => x.Name)
            .Select(Map)
            .ToList();
    }

    public async Task<OrganizationSubdivisionWorkspace> GetSubdivisionWorkspaceAsync(
        int? parentId,
        CancellationToken cancellationToken = default)
    {
        var query = parentId is null ? string.Empty : $"?parentId={parentId.Value}";
        var childrenTask = _httpClient.GetFromJsonAsync<List<SubdivisionContract>>(
            $"api/subdivision/children{query}",
            cancellationToken);
        var pathTask = parentId is null
            ? Task.FromResult(new List<SubdivisionContract>())
            : _httpClient.GetFromJsonAsync<List<SubdivisionContract>>(
                $"api/subdivision/{parentId.Value}/path",
                cancellationToken)!;
        var allTask = _httpClient.GetFromJsonAsync<List<SubdivisionContract>>(
            "api/subdivision",
            cancellationToken);
        await Task.WhenAll(new Task[] { childrenTask, pathTask, allTask });

        static IReadOnlyList<OrganizationSubdivision> Map(List<SubdivisionContract>? items) =>
            (items ?? [])
                .Select(ToOrganizationSubdivision)
                .ToList();

        return new OrganizationSubdivisionWorkspace(
            Map(await childrenTask),
            Map(await pathTask),
            Map(await allTask));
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

    public async Task<IReadOnlyList<OrganizationCharacteristic>> GetCharacteristicsAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<CharacteristicContract>>(
            "api/subdivision-characteristics",
            cancellationToken);
        return (items ?? [])
            .Select(x => new OrganizationCharacteristic(x.Id, x.Name, x.Unit))
            .ToList();
    }

    public async Task<IReadOnlyList<OrganizationCharacteristicDocumentListItem>> GetCharacteristicDocumentsAsync(
        CancellationToken cancellationToken = default)
    {
        var documents = await _httpClient.GetFromJsonAsync<List<CharacteristicDocumentListContract>>(
            "api/subdivision-characteristic-documents",
            cancellationToken);
        return (documents ?? [])
            .Select(document => new OrganizationCharacteristicDocumentListItem(
                ulong.Parse(document.Id),
                document.DocumentNumber,
                document.DocumentNumberYear,
                document.EffectiveDate,
                document.CreatedBy,
                document.UpdatedBy))
            .ToList();
    }

    public async Task<OrganizationCharacteristicDocument?> GetCharacteristicDocumentAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"api/subdivision-characteristic-documents/{id}",
            cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var document = await response.Content.ReadFromJsonAsync<CharacteristicDocumentContract>(
            cancellationToken);
        if (document is null)
        {
            return null;
        }

        return new OrganizationCharacteristicDocument(
            ulong.Parse(document.Id),
            document.DocumentNumber,
            document.DocumentNumberYear,
            document.EffectiveDate,
            document.Lines.Select(line => new OrganizationCharacteristicDocumentLine(
                line.Id,
                line.SubdivisionId,
                line.SubdivisionName,
                line.CharacteristicId,
                line.CharacteristicName,
                line.Unit,
                line.Value)).ToList(),
            document.CreatedAt,
            document.CreatedBy,
            document.UpdatedAt,
            document.UpdatedBy);
    }

    public async Task<IReadOnlyList<OrganizationCharacteristicRegisterEntry>> GetCharacteristicRegisterAsync(
        DateOnly? asOfDate,
        int? subdivisionId = null,
        int? characteristicId = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (asOfDate is DateOnly date) query.Add($"asOfDate={date:yyyy-MM-dd}");
        if (subdivisionId is int subdivision) query.Add($"subdivisionId={subdivision}");
        if (characteristicId is int characteristic) query.Add($"characteristicId={characteristic}");
        var queryString = query.Count == 0 ? string.Empty : $"?{string.Join('&', query)}";
        var entries = await _httpClient.GetFromJsonAsync<List<CharacteristicRegisterContract>>(
            $"api/subdivision-characteristic-register{queryString}",
            cancellationToken);

        return (entries ?? [])
            .Select(x => new OrganizationCharacteristicRegisterEntry(
                (ulong)x.Id,
                ulong.Parse(x.DocumentId),
                x.DocumentNumber,
                x.SubdivisionId,
                x.SubdivisionName,
                x.CharacteristicId,
                x.CharacteristicName,
                x.Unit,
                x.EffectiveDate,
                x.Value))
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
        public string? Description { get; set; }
        public int? ParentId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    private static OrganizationSubdivision Map(SubdivisionContract subdivision) =>
        ToOrganizationSubdivision(subdivision);

    private static OrganizationSubdivision ToOrganizationSubdivision(
        SubdivisionContract subdivision) => new(
        subdivision.Id,
        subdivision.Name,
        subdivision.IsFolder,
        subdivision.Description,
        subdivision.ParentId,
        subdivision.CreatedAt,
        subdivision.UpdatedAt);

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

    private sealed class CharacteristicDocumentContract
    {
        public string Id { get; set; } = "0";
        public string DocumentNumber { get; set; } = string.Empty;
        public int DocumentNumberYear { get; set; }
        public DateOnly EffectiveDate { get; set; }
        public List<CharacteristicDocumentLineContract> Lines { get; set; } = [];
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }

    private sealed class CharacteristicDocumentListContract
    {
        public string Id { get; set; } = "0";
        public string DocumentNumber { get; set; } = string.Empty;
        public int DocumentNumberYear { get; set; }
        public DateOnly EffectiveDate { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
    }

    private sealed class CharacteristicDocumentLineContract
    {
        public int Id { get; set; }
        public int SubdivisionId { get; set; }
        public string SubdivisionName { get; set; } = string.Empty;
        public int CharacteristicId { get; set; }
        public string CharacteristicName { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public decimal Value { get; set; }
    }

    private sealed class CharacteristicRegisterContract
    {
        public int Id { get; set; }
        public string DocumentId { get; set; } = "0";
        public string DocumentNumber { get; set; } = string.Empty;
        public int SubdivisionId { get; set; }
        public string SubdivisionName { get; set; } = string.Empty;
        public int CharacteristicId { get; set; }
        public string CharacteristicName { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public DateOnly EffectiveDate { get; set; }
        public decimal Value { get; set; }
    }
}
