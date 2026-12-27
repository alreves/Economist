using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Globalization;
using Economist.Data.Models;

namespace Api.Tests.Integration;

public class SubdivisionCharacteristicsEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;
    private readonly HttpClient _client;

    public SubdivisionCharacteristicsEndpointsTests(ApiTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CharacteristicDocuments_ManageHistoryAndRegisterValuesByDate()
    {
        var subdivision = await CreateSubdivisionAsync("Корпус " + Guid.NewGuid().ToString("N"));
        var area = await CreateCharacteristicAsync("Площадь " + Guid.NewGuid().ToString("N"), "м²");

        var januaryDocument = await _factory.CreateCharacteristicDocumentAsync(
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
        Assert.StartsWith("ХР", januaryDocument.DocumentNumber);
        Assert.Equal("test-user", januaryDocument.CreatedBy);
        Assert.Null(januaryDocument.UpdatedBy);

        var marchDocument = await _factory.CreateCharacteristicDocumentAsync(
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

        var documentList = await _factory.GetCharacteristicDocumentsAsync(subdivision.Id);
        Assert.Contains(documentList, x => x.Id == januaryDocument.Id);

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

        var updatedCharacteristic = await _factory.UpdateCharacteristicAsync(
            area.Id,
            new SaveSubdivisionCharacteristicDto
            {
                Name = area.Name,
                Unit = "тыс. м²"
            });
        Assert.NotNull(updatedCharacteristic);
        Assert.Equal("тыс. м²", updatedCharacteristic!.Unit);

        var february = await _factory.GetCharacteristicRegisterAsync(
            new DateOnly(2026, 2, 15),
            subdivision.Id);
        var april = await _factory.GetCharacteristicRegisterAsync(
            new DateOnly(2026, 4, 1),
            subdivision.Id);

        var februaryEntry = Assert.Single(february);
        Assert.Equal(1000m, februaryEntry.Value);
        Assert.Equal("м²", februaryEntry.Unit);
        Assert.Equal(1200m, Assert.Single(april).Value);

        var updatedDocument = await _factory.UpdateCharacteristicDocumentAsync(
            januaryDocument.Id,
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

        var januaryAfterUpdate = await _factory.GetCharacteristicRegisterAsync(
            new DateOnly(2026, 1, 15),
            subdivision.Id);
        var februaryAfterUpdate = await _factory.GetCharacteristicRegisterAsync(
            new DateOnly(2026, 2, 15),
            subdivision.Id);
        Assert.Empty(januaryAfterUpdate);
        var updatedFebruaryEntry = Assert.Single(februaryAfterUpdate);
        Assert.Equal(1050m, updatedFebruaryEntry.Value);
        Assert.Equal("тыс. м²", updatedFebruaryEntry.Unit);

        Assert.True(await _factory.DeleteCharacteristicDocumentAsync(januaryDocument.Id));
        Assert.True(await _factory.DeleteCharacteristicDocumentAsync(marchDocument.Id));
        Assert.Empty(await _factory.GetCharacteristicRegisterAsync(
            subdivisionId: subdivision.Id));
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

        await _factory.CreateCharacteristicDocumentAsync(model);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _factory.CreateCharacteristicDocumentAsync(model));
    }

    private async Task<SubdivisionDto> CreateSubdivisionAsync(string name)
    {
        return await _factory.CreateSubdivisionAsync(name);
    }

    private async Task<SubdivisionCharacteristicDto> CreateCharacteristicAsync(
        string name,
        string? unit)
    {
        return await _factory.CreateCharacteristicAsync(name, unit);
    }
}
