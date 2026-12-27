using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Economist.Data.Models;
using Economist.DataAccess.Entities;

namespace Api.Tests.Integration;

public class IncomeExpensesInputsEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly ApiTestFactory _factory;
    private readonly HttpClient _client;

    public IncomeExpensesInputsEndpointsTests(ApiTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task BatchInput_CreatesAndSynchronizesMonthlyRegister()
    {
        var subdivision = await _factory.CreateSubdivisionAsync("Терапия");
        var incomeArticle = await _factory.CreateArticleAsync(
            "Оплата услуг",
            IncomeExpensesTypes.Income);
        var expenseArticle = await _factory.CreateArticleAsync(
            "Медикаменты",
            IncomeExpensesTypes.Expenses);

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
        var createdIncome = await createIncomeResponse.Content
            .ReadFromJsonAsync<IncomeExpensesInputDto>();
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
        var createdExpense = await createExpenseResponse.Content
            .ReadFromJsonAsync<IncomeExpensesInputDto>();
        Assert.NotNull(createdExpense);
        Assert.Equal(IncomeExpensesTypes.Expenses, createdExpense!.TypeId);
        Assert.Equal(2200.75m, createdExpense.Total);
        Assert.StartsWith("ВР", createdExpense.DocumentNumber);

        var incomeWorkspace = await _client.GetAsync(
            "/api/workspaces/income-expenses?year=2026&month=12");
        incomeWorkspace.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(await incomeWorkspace.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.TryGetProperty("inputs", out var workspaceInputs));
            Assert.Equal(2, workspaceInputs.GetArrayLength());
            foreach (var input in workspaceInputs.EnumerateArray())
            {
                Assert.False(input.TryGetProperty("createdBy", out _));
                Assert.False(input.TryGetProperty("updatedBy", out _));
            }
            Assert.False(json.RootElement.TryGetProperty("subdivisions", out _));
            Assert.False(json.RootElement.TryGetProperty("articles", out _));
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

        var register = await _factory.GetRegisterAsync(2026, 12, subdivision.Id);
        Assert.Equal(2, register.Count);
        Assert.Contains(register, x =>
            x.TypeId == IncomeExpensesTypes.Income && x.Amount == 15000.50m);
        Assert.Contains(register, x =>
            x.TypeId == IncomeExpensesTypes.Expenses && x.Amount == 2200.75m);
        Assert.Contains(register, x => x.DocumentNumber == createdIncome.DocumentNumber);
        Assert.Contains(register, x => x.InputId == createdIncome.Id);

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
        var updatedIncome = await updateResponse.Content
            .ReadFromJsonAsync<IncomeExpensesInputDto>();
        Assert.Equal("test-user", updatedIncome!.UpdatedBy);

        var updatedInputForm = await _client.GetAsync(
            $"/api/workspaces/income-expenses/form?id={createdIncome.Id}");
        updatedInputForm.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(await updatedInputForm.Content.ReadAsStringAsync()))
        {
            Assert.Equal("test-user", json.RootElement.GetProperty("createdBy").GetString());
            Assert.Equal("test-user", json.RootElement.GetProperty("updatedBy").GetString());
        }

        var updatedRegister = await _factory.GetRegisterAsync(2026, 12, subdivision.Id);
        Assert.Equal(2, updatedRegister.Count);
        Assert.Contains(updatedRegister, x =>
            x.DocumentId == createdIncome.Id && x.Amount == 16000m);

        (await _client.DeleteAsync($"/api/income-expenses-inputs/{createdIncome.Id}"))
            .EnsureSuccessStatusCode();
        (await _client.DeleteAsync($"/api/income-expenses-inputs/{createdExpense.Id}"))
            .EnsureSuccessStatusCode();
        Assert.Empty(await _factory.GetRegisterAsync(2026, 12, subdivision.Id));
    }

    [Fact]
    public async Task CreateInput_WithFolderLine_ReturnsBadRequest()
    {
        var subdivision = await _factory.CreateSubdivisionAsync("Поликлиника");
        var folder = await _factory.CreateFolderAsync("Расходы");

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
    public async Task CreateInput_WithArticleOfAnotherType_ReturnsBadRequest()
    {
        var subdivision = await _factory.CreateSubdivisionAsync("Стационар");
        var expenseArticle = await _factory.CreateArticleAsync(
            "Питание",
            IncomeExpensesTypes.Expenses);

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
}
