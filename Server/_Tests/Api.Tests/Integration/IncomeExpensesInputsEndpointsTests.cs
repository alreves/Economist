using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Economist.Data.Models;
using Economist.DataAccess.Entities;

namespace Api.Tests.Integration;

public class IncomeExpensesInputsEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public IncomeExpensesInputsEndpointsTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task BatchInput_CreatesAndSynchronizesMonthlyRegister()
    {
        var subdivision = await CreateSubdivisionAsync("Терапия");
        var incomeArticle = await CreateArticleAsync("Оплата услуг", IncomeExpensesTypes.Income);
        var expenseArticle = await CreateArticleAsync("Медикаменты", IncomeExpensesTypes.Expenses);

        var createIncomeResponse = await _client.PostAsJsonAsync(
            "/api/income-expenses-inputs",
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Income,
                OperationDate = new DateOnly(2026, 12, 10),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = incomeArticle.Id,
                        Amount = 15000.50m
                    }
                ]
            });

        Assert.Equal(HttpStatusCode.Created, createIncomeResponse.StatusCode);
        var createdIncome = await createIncomeResponse.Content.ReadFromJsonAsync<IncomeExpensesInputDto>();
        Assert.NotNull(createdIncome);
        Assert.Equal(IncomeExpensesTypes.Income, createdIncome!.TypeId);
        Assert.Single(createdIncome.Lines);
        Assert.Equal(15000.50m, createdIncome.Total);
        Assert.StartsWith("ВД", createdIncome.DocumentNumber);
        Assert.Equal(8, createdIncome.DocumentNumber.Length);
        Assert.Equal("test-user", createdIncome.CreatedBy);
        Assert.Null(createdIncome.UpdatedBy);

        var createExpenseResponse = await _client.PostAsJsonAsync(
            "/api/income-expenses-inputs",
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Expenses,
                OperationDate = new DateOnly(2026, 12, 10),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = expenseArticle.Id,
                        Amount = 2200.75m
                    }
                ]
            });

        Assert.Equal(HttpStatusCode.Created, createExpenseResponse.StatusCode);
        var createdExpense = await createExpenseResponse.Content.ReadFromJsonAsync<IncomeExpensesInputDto>();
        Assert.NotNull(createdExpense);
        Assert.Equal(IncomeExpensesTypes.Expenses, createdExpense!.TypeId);
        Assert.Single(createdExpense.Lines);
        Assert.Equal(2200.75m, createdExpense.Total);
        Assert.StartsWith("ВР", createdExpense.DocumentNumber);
        Assert.Equal("test-user", createdExpense.CreatedBy);
        Assert.Null(createdExpense.UpdatedBy);

        var inputsResponse = await _client.GetAsync(
            $"/api/income-expenses-inputs?year=2026&month=12&subdivisionId={subdivision.Id}");
        Assert.Equal(HttpStatusCode.OK, inputsResponse.StatusCode);
        var inputs = await inputsResponse.Content.ReadFromJsonAsync<List<IncomeExpensesInputListItemDto>>();
        Assert.Equal(2, inputs!.Count);
        Assert.Contains(inputs, x => x.Id == createdIncome.Id && x.TypeId == IncomeExpensesTypes.Income);
        Assert.Contains(inputs, x => x.Id == createdExpense.Id && x.TypeId == IncomeExpensesTypes.Expenses);
        Assert.All(inputs, x => Assert.True(x.LineCount > 0));

        var incomeWorkspace = await _client.GetAsync(
            "/api/workspaces/income-expenses?year=2026&month=12");
        incomeWorkspace.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(await incomeWorkspace.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.TryGetProperty("inputs", out var workspaceInputs));
            foreach (var input in workspaceInputs.EnumerateArray())
            {
                Assert.False(input.TryGetProperty("createdBy", out _));
                Assert.False(input.TryGetProperty("updatedBy", out _));
            }
            Assert.False(json.RootElement.TryGetProperty("subdivisions", out _));
            Assert.False(json.RootElement.TryGetProperty("incomeArticles", out _));
            Assert.False(json.RootElement.TryGetProperty("expenseArticles", out _));
        }

        var inputForm = await _client.GetAsync(
            $"/api/workspaces/income-expenses/form?id={createdIncome.Id}");
        inputForm.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(await inputForm.Content.ReadAsStringAsync()))
        {
            Assert.Equal("test-user", json.RootElement.GetProperty("createdBy").GetString());
            Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("updatedBy").ValueKind);
            Assert.Equal(1, json.RootElement.GetProperty("lines").GetArrayLength());
            Assert.True(json.RootElement.GetProperty("articles").GetArrayLength() > 0);
            Assert.True(json.RootElement.GetProperty("subdivisions").GetArrayLength() > 0);
        }

        var registerResponse = await _client.GetAsync(
            $"/api/income-expenses-register?year=2026&month=12&subdivisionId={subdivision.Id}");
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
        var register = await registerResponse.Content.ReadFromJsonAsync<List<IncomeExpensesRegisterEntryDto>>();
        Assert.NotNull(register);
        Assert.Equal(2, register!.Count);
        Assert.Contains(register, x => x.TypeId == IncomeExpensesTypes.Income && x.Amount == 15000.50m);
        Assert.Contains(register, x => x.TypeId == IncomeExpensesTypes.Expenses && x.Amount == 2200.75m);
        Assert.Contains(register, x => x.InputId == createdIncome.Id);
        Assert.Contains(register, x => x.InputId == createdExpense.Id);
        Assert.Contains(register, x => x.DocumentNumber == createdIncome.DocumentNumber);
        Assert.Contains(register, x => x.DocumentNumber == createdExpense.DocumentNumber);
        Assert.All(register, x =>
            Assert.Equal(DocumentType.IncomeExpensesInput, x.DocumentType));
        Assert.Contains(register, x => x.DocumentId == createdIncome.Id);
        Assert.Contains(register, x => x.DocumentId == createdExpense.Id);

        var novemberResponse = await _client.GetAsync(
            $"/api/income-expenses-register?year=2026&month=11&subdivisionId={subdivision.Id}");
        Assert.Equal(HttpStatusCode.OK, novemberResponse.StatusCode);
        Assert.Equal("[]", (await novemberResponse.Content.ReadAsStringAsync()).Trim());

        var keptLine = createdIncome.Lines[0];
        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/income-expenses-inputs/{createdIncome.Id}",
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Income,
                OperationDate = new DateOnly(2026, 12, 15),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        Id = keptLine.Id,
                        ArticleId = incomeArticle.Id,
                        Amount = 16000m
                    }
                ]
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedIncome = await updateResponse.Content.ReadFromJsonAsync<IncomeExpensesInputDto>();
        Assert.NotNull(updatedIncome);
        Assert.Equal("test-user", updatedIncome!.CreatedBy);
        Assert.Equal("test-user", updatedIncome.UpdatedBy);

        var updatedInputForm = await _client.GetAsync(
            $"/api/workspaces/income-expenses/form?id={createdIncome.Id}");
        updatedInputForm.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(await updatedInputForm.Content.ReadAsStringAsync()))
        {
            Assert.Equal("test-user", json.RootElement.GetProperty("createdBy").GetString());
            Assert.Equal("test-user", json.RootElement.GetProperty("updatedBy").GetString());
        }

        var updatedRegister = await _client.GetFromJsonAsync<List<IncomeExpensesRegisterEntryDto>>(
            $"/api/income-expenses-register?year=2026&month=12&subdivisionId={subdivision.Id}");
        Assert.NotNull(updatedRegister);
        Assert.Equal(2, updatedRegister!.Count);
        Assert.Contains(updatedRegister, x => x.DocumentId == createdIncome.Id && x.TypeId == IncomeExpensesTypes.Income && x.Amount == 16000m);

        var deleteIncomeResponse = await _client.DeleteAsync($"/api/income-expenses-inputs/{createdIncome.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteIncomeResponse.StatusCode);
        var deleteExpenseResponse = await _client.DeleteAsync($"/api/income-expenses-inputs/{createdExpense.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteExpenseResponse.StatusCode);

        var emptyRegister = await _client.GetFromJsonAsync<List<IncomeExpensesRegisterEntryDto>>(
            $"/api/income-expenses-register?year=2026&month=12&subdivisionId={subdivision.Id}");
        Assert.NotNull(emptyRegister);
        Assert.Empty(emptyRegister!);
    }

    [Fact]
    public async Task CreateInput_WithFolderLine_ReturnsBadRequest()
    {
        var subdivision = await CreateSubdivisionAsync("Поликлиника");
        var folder = await CreateFolderAsync("Расходы");

        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-inputs",
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Income,
                OperationDate = new DateOnly(2026, 12, 1),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = folder.Id,
                        Amount = 100m
                    }
                ]
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateInput_WithoutLines_ReturnsBadRequest()
    {
        var subdivision = await CreateSubdivisionAsync("Стационар");

        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-inputs",
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Income,
                OperationDate = new DateOnly(2026, 12, 1)
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetRegister_WithInvalidMonth_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/api/income-expenses-register?year=2026&month=13");
        var workspaceResponse = await _client.GetAsync(
            "/api/workspaces/income-expenses-register?year=2026&month=13");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, workspaceResponse.StatusCode);
    }

    [Fact]
    public async Task CreateInput_WithArticleOfAnotherType_ReturnsBadRequest()
    {
        var subdivision = await CreateSubdivisionAsync("Стационар");
        var expenseArticle = await CreateArticleAsync("Питание", IncomeExpensesTypes.Expenses);

        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-inputs",
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Income,
                OperationDate = new DateOnly(2026, 12, 1),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = expenseArticle.Id,
                        Amount = 100m
                    }
                ]
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterProtectsUsedSubdivisionAndArticles()
    {
        var subdivision = await CreateSubdivisionAsync("Хирургия");
        var folder = await CreateFolderAsync("Затраты");
        var article = await CreateArticleAsync("Перевязочные материалы", IncomeExpensesTypes.Expenses, folder.Id);
        var created = await CreateInputAsync(
            subdivision.Id,
            article.Id,
            IncomeExpensesTypes.Expenses,
            new DateOnly(2026, 12, 5));

        var subdivisionDelete = await _client.DeleteAsync($"/api/subdivision/{subdivision.Id}");
        Assert.Equal(HttpStatusCode.Conflict, subdivisionDelete.StatusCode);

        var articleUpdate = await _client.PutAsJsonAsync(
            $"/api/income-expenses-items/{article.Id}",
            new SaveIncomeExpensesItemDto
            {
                Name = article.Name,
                TypeId = IncomeExpensesTypes.Income,
                ParentId = folder.Id
            });
        Assert.Equal(HttpStatusCode.Conflict, articleUpdate.StatusCode);

        var folderDelete = await _client.DeleteAsync($"/api/income-expenses-items/{folder.Id}");
        Assert.Equal(HttpStatusCode.Conflict, folderDelete.StatusCode);

        var inputDelete = await _client.DeleteAsync($"/api/income-expenses-inputs/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, inputDelete.StatusCode);

        var articleDelete = await _client.DeleteAsync($"/api/income-expenses-items/{folder.Id}");
        Assert.Equal(HttpStatusCode.NoContent, articleDelete.StatusCode);

        var subdivisionDeleteAfterCleanup = await _client.DeleteAsync($"/api/subdivision/{subdivision.Id}");
        Assert.Equal(HttpStatusCode.NoContent, subdivisionDeleteAfterCleanup.StatusCode);
    }

    private async Task<SubdivisionDto> CreateSubdivisionAsync(string name)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/subdivision",
            new SaveSubdivisionDto { Name = $"{name} {Guid.NewGuid():N}" });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<SubdivisionDto>())!;
    }

    private async Task<IncomeExpensesItemDto> CreateArticleAsync(
        string name,
        IncomeExpensesTypes type,
        int? parentId = null)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = name,
                TypeId = type,
                ParentId = parentId
            });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<IncomeExpensesItemDto>())!;
    }

    private async Task<IncomeExpensesItemDto> CreateFolderAsync(string name)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = name,
                IsFolder = true
            });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<IncomeExpensesItemDto>())!;
    }

    private async Task<IncomeExpensesInputDto> CreateInputAsync(
        int subdivisionId,
        int articleId,
        IncomeExpensesTypes typeId,
        DateOnly operationDate)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-inputs",
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivisionId,
                TypeId = typeId,
                OperationDate = operationDate,
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = articleId,
                        Amount = 3500m
                    }
                ]
            });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<IncomeExpensesInputDto>())!;
    }
}
