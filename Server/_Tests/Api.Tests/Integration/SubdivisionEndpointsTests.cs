using System.Net;
using System.Net.Http.Json;
using Economist.Data.Models;

namespace Api.Tests.Integration;

public class SubdivisionEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public SubdivisionEndpointsTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Crud_Flow_Works()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/api/subdivision",
            new SaveSubdivisionDto { Name = "IT", Description = "IT department" });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<SubdivisionDto>();
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);

        var getResponse = await _client.GetAsync($"/api/subdivision/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/subdivision/{created.Id}",
            new SaveSubdivisionDto { Name = "IT-2", Description = "Updated" });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<SubdivisionDto>();
        Assert.Equal("IT-2", updated!.Name);

        var deleteResponse = await _client.DeleteAsync($"/api/subdivision/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var missingResponse = await _client.GetAsync($"/api/subdivision/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    [Fact]
    public async Task Create_WithEmptyName_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/subdivision",
            new SaveSubdivisionDto { Name = string.Empty });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WhenMissing_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/subdivision/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Hierarchy_NavigatesByChildrenAndPathAndDeletesSubtree()
    {
        var folderResponse = await _client.PostAsJsonAsync(
            "/api/subdivision",
            new SaveSubdivisionDto
            {
                Name = "Корпуса " + Guid.NewGuid().ToString("N"),
                IsFolder = true
            });
        folderResponse.EnsureSuccessStatusCode();
        var folder = (await folderResponse.Content.ReadFromJsonAsync<SubdivisionDto>())!;

        var childResponse = await _client.PostAsJsonAsync(
            "/api/subdivision",
            new SaveSubdivisionDto
            {
                Name = "Терапия " + Guid.NewGuid().ToString("N"),
                ParentId = folder.Id
            });
        Assert.Equal(HttpStatusCode.Created, childResponse.StatusCode);
        var child = (await childResponse.Content.ReadFromJsonAsync<SubdivisionDto>())!;

        var children = await _client.GetFromJsonAsync<List<SubdivisionDto>>(
            $"/api/subdivision/children?parentId={folder.Id}");
        var path = await _client.GetFromJsonAsync<List<SubdivisionDto>>(
            $"/api/subdivision/{child.Id}/path");

        Assert.Contains(children!, x => x.Id == child.Id);
        Assert.Equal([folder.Id, child.Id], path!.Select(x => x.Id));

        var deleteResponse = await _client.DeleteAsync($"/api/subdivision/{folder.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await _client.GetAsync($"/api/subdivision/{child.Id}")).StatusCode);
    }
}
