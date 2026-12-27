using System.Net;
using System.Net.Http.Json;
using Economist.Data.Models;
using Economist.DataAccess.Entities;

namespace Api.Tests.Integration;

public class ConditionallyFixedExpenseEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public ConditionallyFixedExpenseEndpointsTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Document_DistributesExpenseAndSynchronizesMainRegister()
    {
        var first = await CreateSubdivisionAsync("Корпус 1 " + Guid.NewGuid().ToString("N"));
        var second = await CreateSubdivisionAsync("Корпус 2 " + Guid.NewGuid().ToString("N"));
        var characteristic = await CreateCharacteristicAsync();
        await CreateCharacteristicValuesAsync(characteristic.Id, first.Id, second.Id);
        var article = await CreateExpenseArticleAsync();

        var createResponse = await _client.PostAsJsonAsync(
            "/api/conditionally-fixed-expense-documents",
            new SaveConditionallyFixedExpenseDocumentDto
            {
                OperationDate = new DateOnly(2026, 3, 15),
                ArticleId = article.Id,
                CharacteristicId = characteristic.Id,
                TotalAmount = 1000m,
                SubdivisionIds = [first.Id, second.Id]
            });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content
            .ReadFromJsonAsync<ConditionallyFixedExpenseDocumentDto>();
        Assert.NotNull(created);
        Assert.Equal(2, created!.Allocations.Count);
        Assert.StartsWith("УП", created.DocumentNumber);
        Assert.Equal(400m, created.Allocations.Single(x => x.SubdivisionId == first.Id).Amount);
        Assert.Equal(600m, created.Allocations.Single(x => x.SubdivisionId == second.Id).Amount);
        Assert.Equal("test-user", created.CreatedBy);

        var articleTypeChange = await _client.PutAsJsonAsync(
            $"/api/income-expenses-items/{article.Id}",
            new SaveIncomeExpensesItemDto
            {
                Name = article.Name,
                TypeId = IncomeExpensesTypes.Income
            });
        Assert.Equal(HttpStatusCode.Conflict, articleTypeChange.StatusCode);

        var articleDelete = await _client.DeleteAsync(
            $"/api/income-expenses-items/{article.Id}");
        Assert.Equal(HttpStatusCode.Conflict, articleDelete.StatusCode);

        var register = await _client.GetFromJsonAsync<List<IncomeExpensesRegisterEntryDto>>(
            "/api/income-expenses-register?year=2026&month=3");
        Assert.NotNull(register);
        Assert.All(register!, entry =>
        {
            Assert.Equal(IncomeExpensesTypes.Expenses, entry.TypeId);
            Assert.Equal(DocumentType.ConditionallyFixedExpense, entry.DocumentType);
            Assert.Equal(created.Id, entry.DocumentId);
            Assert.Equal(created.DocumentNumber, entry.DocumentNumber);
            Assert.Equal(created.Id, entry.ConditionallyFixedExpenseDocumentId);
            Assert.Null(entry.InputId);
        });
        Assert.Equal(1000m, register!.Sum(x => x.Amount));

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/conditionally-fixed-expense-documents/{created.Id}",
            new SaveConditionallyFixedExpenseDocumentDto
            {
                OperationDate = new DateOnly(2026, 3, 20),
                ArticleId = article.Id,
                CharacteristicId = characteristic.Id,
                TotalAmount = 2000m,
                SubdivisionIds = [first.Id, second.Id]
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content
            .ReadFromJsonAsync<ConditionallyFixedExpenseDocumentDto>();
        Assert.Equal(800m, updated!.Allocations.Single(x => x.SubdivisionId == first.Id).Amount);
        Assert.Equal("test-user", updated.UpdatedBy);

        var updatedRegister = await _client.GetFromJsonAsync<List<IncomeExpensesRegisterEntryDto>>(
            "/api/income-expenses-register?year=2026&month=3");
        Assert.Equal(2000m, updatedRegister!.Sum(x => x.Amount));

        var deleteResponse = await _client.DeleteAsync(
            $"/api/conditionally-fixed-expense-documents/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        var emptyRegister = await _client.GetFromJsonAsync<List<IncomeExpensesRegisterEntryDto>>(
            "/api/income-expenses-register?year=2026&month=3");
        Assert.Empty(emptyRegister!);
    }

    private async Task<SubdivisionDto> CreateSubdivisionAsync(string name)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/subdivision",
            new SaveSubdivisionDto { Name = name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SubdivisionDto>())!;
    }

    private async Task<SubdivisionCharacteristicDto> CreateCharacteristicAsync()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/subdivision-characteristics",
            new SaveSubdivisionCharacteristicDto
            {
                Name = "Площадь " + Guid.NewGuid().ToString("N"),
                Unit = "м²"
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SubdivisionCharacteristicDto>())!;
    }

    private async Task CreateCharacteristicValuesAsync(
        int characteristicId,
        int firstSubdivisionId,
        int secondSubdivisionId)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/subdivision-characteristic-documents",
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = new DateOnly(2026, 1, 1),
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = firstSubdivisionId,
                        CharacteristicId = characteristicId,
                        Value = 40m
                    },
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = secondSubdivisionId,
                        CharacteristicId = characteristicId,
                        Value = 60m
                    }
                ]
            });
        response.EnsureSuccessStatusCode();
    }

    private async Task<IncomeExpensesItemDto> CreateExpenseArticleAsync()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/income-expenses-items",
            new SaveIncomeExpensesItemDto
            {
                Name = "Условно-постоянные расходы " + Guid.NewGuid().ToString("N"),
                TypeId = IncomeExpensesTypes.Expenses
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IncomeExpensesItemDto>())!;
    }
}
