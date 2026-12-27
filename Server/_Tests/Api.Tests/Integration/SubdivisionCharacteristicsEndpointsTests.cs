using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Globalization;
using Economist.Data.Models;

namespace Api.Tests.Integration;

public class SubdivisionCharacteristicsEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public SubdivisionCharacteristicsEndpointsTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CharacteristicDocuments_ManageHistoryAndRegisterValuesByDate()
    {
        var subdivision = await CreateSubdivisionAsync("Корпус " + Guid.NewGuid().ToString("N"));
        var area = await CreateCharacteristicAsync("Площадь " + Guid.NewGuid().ToString("N"), "м²");

        var januaryResponse = await _client.PostAsJsonAsync(
            "/api/subdivision-characteristic-documents",
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = new DateOnly(2026, 1, 1),
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = subdivision.Id,
                        CharacteristicId = area.Id,
                        Value = 1000m
                    }
                ]
            });
        Assert.Equal(HttpStatusCode.Created, januaryResponse.StatusCode);
        var januaryDocument = await januaryResponse.Content
            .ReadFromJsonAsync<SubdivisionCharacteristicDocumentDto>();
        Assert.NotNull(januaryDocument);
        Assert.StartsWith("ХР", januaryDocument!.DocumentNumber);
        Assert.Equal("test-user", januaryDocument!.CreatedBy);
        Assert.Null(januaryDocument.UpdatedBy);

        var marchResponse = await _client.PostAsJsonAsync(
            "/api/subdivision-characteristic-documents",
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = new DateOnly(2026, 3, 1),
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = subdivision.Id,
                        CharacteristicId = area.Id,
                        Value = 1200m
                    }
                ]
            });
        Assert.Equal(HttpStatusCode.Created, marchResponse.StatusCode);
        var marchDocument = await marchResponse.Content
            .ReadFromJsonAsync<SubdivisionCharacteristicDocumentDto>();
        Assert.NotNull(marchDocument);

        var documentList = await _client.GetFromJsonAsync<List<SubdivisionCharacteristicDocumentListItemDto>>(
            $"/api/subdivision-characteristic-documents?subdivisionId={subdivision.Id}");
        Assert.NotNull(documentList);
        Assert.Contains(documentList!, x => x.Id == januaryDocument.Id);

        var workspaceResponse = await _client.GetAsync(
            $"/api/workspaces/subdivision-characteristics?asOfDate=2026-01-15&subdivisionId={subdivision.Id}");
        workspaceResponse.EnsureSuccessStatusCode();
        string workspaceDocumentId;
        using (var workspaceJson = JsonDocument.Parse(
            await workspaceResponse.Content.ReadAsStringAsync()))
        {
            var workspaceDocument = workspaceJson.RootElement
                .GetProperty("documents")
                .EnumerateArray()
                .Single(x => x.GetProperty("documentNumber").GetString()
                    == januaryDocument.DocumentNumber);
            var idElement = workspaceDocument.GetProperty("id");
            Assert.Equal(JsonValueKind.String, idElement.ValueKind);
            workspaceDocumentId = idElement.GetString()!;
            Assert.Equal(
                januaryDocument.Id.ToString(CultureInfo.InvariantCulture),
                workspaceDocumentId);
            Assert.False(workspaceDocument.TryGetProperty("createdBy", out _));
            Assert.False(workspaceDocument.TryGetProperty("updatedBy", out _));

            var registerEntry = workspaceJson.RootElement
                .GetProperty("registerEntries")
                .EnumerateArray()
                .Single(x => x.GetProperty("documentNumber").GetString()
                    == januaryDocument.DocumentNumber);
            Assert.Equal(JsonValueKind.String, registerEntry.GetProperty("id").ValueKind);
            Assert.Equal(
                workspaceDocumentId,
                registerEntry.GetProperty("documentId").GetString());
        }

        var characteristicDocumentFormById = await _client.GetAsync(
            $"/api/workspaces/subdivision-characteristics/documents/form?id={workspaceDocumentId}");
        characteristicDocumentFormById.EnsureSuccessStatusCode();

        var characteristicDocumentForm = await _client.GetAsync(
            $"/api/workspaces/subdivision-characteristics/documents/form?id={januaryDocument.Id}");
        characteristicDocumentForm.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(await characteristicDocumentForm.Content.ReadAsStringAsync()))
        {
            Assert.Equal("test-user", json.RootElement.GetProperty("createdBy").GetString());
            Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("updatedBy").ValueKind);
            Assert.Equal(1, json.RootElement.GetProperty("lines").GetArrayLength());
            Assert.True(json.RootElement.GetProperty("subdivisions").GetArrayLength() > 0);
            Assert.True(json.RootElement.GetProperty("characteristics").GetArrayLength() > 0);
        }

        var characteristicUpdateResponse = await _client.PutAsJsonAsync(
            $"/api/subdivision-characteristics/{area.Id}",
            new SaveSubdivisionCharacteristicDto
            {
                Name = area.Name,
                Unit = "тыс. м²"
            });
        Assert.Equal(HttpStatusCode.OK, characteristicUpdateResponse.StatusCode);

        var february = await _client.GetFromJsonAsync<List<SubdivisionCharacteristicRegisterEntryDto>>(
            $"/api/subdivision-characteristic-register?asOfDate=2026-02-15&subdivisionId={subdivision.Id}");
        var april = await _client.GetFromJsonAsync<List<SubdivisionCharacteristicRegisterEntryDto>>(
            $"/api/subdivision-characteristic-register?asOfDate=2026-04-01&subdivisionId={subdivision.Id}");

        var februaryEntry = Assert.Single(february!);
        Assert.Equal(1000m, februaryEntry.Value);
        Assert.Equal("м²", februaryEntry.Unit);
        Assert.Equal(1200m, Assert.Single(april!).Value);

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/subdivision-characteristic-documents/{januaryDocument.Id}",
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = new DateOnly(2026, 2, 1),
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        Id = januaryDocument.Lines[0].Id,
                        SubdivisionId = subdivision.Id,
                        CharacteristicId = area.Id,
                        Value = 1050m
                    }
                ]
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedDocument = await updateResponse.Content
            .ReadFromJsonAsync<SubdivisionCharacteristicDocumentDto>();
        Assert.NotNull(updatedDocument);
        Assert.Equal("test-user", updatedDocument!.CreatedBy);
        Assert.Equal("test-user", updatedDocument.UpdatedBy);

        var updatedCharacteristicDocumentForm = await _client.GetAsync(
            $"/api/workspaces/subdivision-characteristics/documents/form?id={januaryDocument.Id}");
        updatedCharacteristicDocumentForm.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(
            await updatedCharacteristicDocumentForm.Content.ReadAsStringAsync()))
        {
            Assert.Equal("test-user", json.RootElement.GetProperty("createdBy").GetString());
            Assert.Equal("test-user", json.RootElement.GetProperty("updatedBy").GetString());
        }

        var januaryAfterUpdate = await _client.GetFromJsonAsync<List<SubdivisionCharacteristicRegisterEntryDto>>(
            $"/api/subdivision-characteristic-register?asOfDate=2026-01-15&subdivisionId={subdivision.Id}");
        var februaryAfterUpdate = await _client.GetFromJsonAsync<List<SubdivisionCharacteristicRegisterEntryDto>>(
            $"/api/subdivision-characteristic-register?asOfDate=2026-02-15&subdivisionId={subdivision.Id}");
        Assert.Empty(januaryAfterUpdate!);
        var updatedFebruaryEntry = Assert.Single(februaryAfterUpdate!);
        Assert.Equal(1050m, updatedFebruaryEntry.Value);
        Assert.Equal("тыс. м²", updatedFebruaryEntry.Unit);

        var characteristicDeleteWhileUsed = await _client.DeleteAsync(
            $"/api/subdivision-characteristics/{area.Id}");
        Assert.Equal(HttpStatusCode.Conflict, characteristicDeleteWhileUsed.StatusCode);

        (await _client.DeleteAsync(
            $"/api/subdivision-characteristic-documents/{januaryDocument.Id}")).EnsureSuccessStatusCode();
        (await _client.DeleteAsync(
            $"/api/subdivision-characteristic-documents/{marchDocument!.Id}")).EnsureSuccessStatusCode();

        var registerAfterDelete = await _client.GetAsync(
            $"/api/subdivision-characteristic-register?subdivisionId={subdivision.Id}");
        Assert.Equal(HttpStatusCode.OK, registerAfterDelete.StatusCode);
        Assert.Equal("[]", (await registerAfterDelete.Content.ReadAsStringAsync()).Trim());

        var characteristicDelete = await _client.DeleteAsync(
            $"/api/subdivision-characteristics/{area.Id}");
        Assert.Equal(HttpStatusCode.NoContent, characteristicDelete.StatusCode);
    }

    [Fact]
    public async Task CreateDocument_WithDuplicatePairAndDate_ReturnsConflict()
    {
        var subdivision = await CreateSubdivisionAsync("Корпус " + Guid.NewGuid().ToString("N"));
        var area = await CreateCharacteristicAsync("Площадь " + Guid.NewGuid().ToString("N"), "м²");
        var model = new SaveSubdivisionCharacteristicDocumentDto
        {
            EffectiveDate = new DateOnly(2026, 5, 1),
            Lines =
            [
                new SaveSubdivisionCharacteristicDocumentLineDto
                {
                    SubdivisionId = subdivision.Id,
                    CharacteristicId = area.Id,
                    Value = 500m
                }
            ]
        };

        (await _client.PostAsJsonAsync("/api/subdivision-characteristic-documents", model))
            .EnsureSuccessStatusCode();
        var duplicateResponse = await _client.PostAsJsonAsync(
            "/api/subdivision-characteristic-documents",
            model);

        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
    }

    private async Task<SubdivisionDto> CreateSubdivisionAsync(string name)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/subdivision",
            new SaveSubdivisionDto { Name = name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SubdivisionDto>())!;
    }

    private async Task<SubdivisionCharacteristicDto> CreateCharacteristicAsync(
        string name,
        string? unit)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/subdivision-characteristics",
            new SaveSubdivisionCharacteristicDto { Name = name, Unit = unit });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SubdivisionCharacteristicDto>())!;
    }
}
