using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Api.Tests.Integration;

public class UserSettingsEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public UserSettingsEndpointsTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Settings_CanBeStoredListedUpdatedAndDeleted()
    {
        const string key = "popup-size.subdivision-task-performance-document-editor";
        var setResponse = await _client.PutAsJsonAsync(
            $"/api/user-settings/{key}",
            new { width = 820, height = 610 });

        Assert.Equal(HttpStatusCode.OK, setResponse.StatusCode);
        var saved = await setResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(820, saved.GetProperty("width").GetInt32());

        var all = await _client.GetFromJsonAsync<Dictionary<string, JsonElement>>(
            "/api/user-settings");
        Assert.NotNull(all);
        Assert.Equal(610, all![key].GetProperty("height").GetInt32());

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/user-settings/{key}",
            new { width = 940, height = 680 });
        updateResponse.EnsureSuccessStatusCode();
        var updated = await _client.GetFromJsonAsync<JsonElement>(
            $"/api/user-settings/{key}");
        Assert.Equal(940, updated.GetProperty("width").GetInt32());

        var deleteResponse = await _client.DeleteAsync($"/api/user-settings/{key}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await _client.GetAsync($"/api/user-settings/{key}")).StatusCode);
    }
}
