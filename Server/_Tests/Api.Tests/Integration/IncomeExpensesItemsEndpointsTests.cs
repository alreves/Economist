using System.Net;
using System.Net.Http.Json;
using Economist.Data.Models;
using Economist.DataAccess.Entities;

namespace Api.Tests.Integration;

public class IncomeExpensesItemsEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public IncomeExpensesItemsEndpointsTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Crud_Flow_Works()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = "Income",
                TypeId = IncomeExpensesTypes.Income
            });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<IncomeExpensesItemDto>();
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);
        Assert.Equal(IncomeExpensesTypes.Income, created.TypeId);

        var childResponse = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = "Salary",
                TypeId = IncomeExpensesTypes.Income,
                ParentId = created.Id
            });
        Assert.Equal(HttpStatusCode.Created, childResponse.StatusCode);

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/income-expenses-items/{created.Id}",
            new SaveIncomeExpensesItemDto
            {
                Name = "Income updated",
                TypeId = IncomeExpensesTypes.Income
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<IncomeExpensesItemDto>();
        Assert.Equal("Income updated", updated!.Name);

        var deleteResponse = await _client.DeleteAsync($"/api/income-expenses-items/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var missingResponse = await _client.GetAsync($"/api/income-expenses-items/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    [Fact]
    public async Task Create_WithEmptyName_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = string.Empty,
                TypeId = IncomeExpensesTypes.Income
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithMissingParent_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = "Orphan",
                TypeId = IncomeExpensesTypes.Income,
                ParentId = 999999
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_Folder_WithoutType_Succeeds()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = "Income folder",
                IsFolder = true,
                TypeId = null
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<IncomeExpensesItemDto>();
        Assert.NotNull(created);
        Assert.True(created!.IsFolder);
        Assert.Null(created.TypeId);
    }

    [Fact]
    public async Task Create_NonFolder_WithoutType_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = "Element without type",
                IsFolder = false,
                TypeId = null
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Children_And_Path_Endpoints_Work()
    {
        var folderResponse = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = "Folder",
                IsFolder = true,
                TypeId = null
            });
        Assert.Equal(HttpStatusCode.Created, folderResponse.StatusCode);
        var folder = await folderResponse.Content.ReadFromJsonAsync<IncomeExpensesItemDto>();
        Assert.NotNull(folder);

        var elementResponse = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = "Element",
                IsFolder = false,
                TypeId = IncomeExpensesTypes.Income,
                ParentId = folder!.Id
            });
        Assert.Equal(HttpStatusCode.Created, elementResponse.StatusCode);
        var element = await elementResponse.Content.ReadFromJsonAsync<IncomeExpensesItemDto>();
        Assert.NotNull(element);

        var childrenResponse = await _client.GetAsync(
            $"/api/income-expenses-items/children?parentId={folder.Id}");
        Assert.Equal(HttpStatusCode.OK, childrenResponse.StatusCode);
        var children = await childrenResponse.Content.ReadFromJsonAsync<List<IncomeExpensesItemDto>>();
        Assert.NotNull(children);
        Assert.Single(children!);
        Assert.Equal(element!.Id, children![0].Id);

        var pathResponse = await _client.GetAsync($"/api/income-expenses-items/{element.Id}/path");
        Assert.Equal(HttpStatusCode.OK, pathResponse.StatusCode);
        var path = await pathResponse.Content.ReadFromJsonAsync<List<IncomeExpensesItemDto>>();
        Assert.NotNull(path);
        Assert.Equal([folder.Id, element.Id], path!.Select(x => x.Id));
    }
}
