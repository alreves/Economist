using System.Net;
using System.Net.Http.Json;
using Economist.Data.FixedExpenses;
using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess.Entities;

namespace Api.FixedExpenses;

public sealed class HttpConditionallyFixedExpenseDocumentClient
    : IConditionallyFixedExpenseDocumentClient
{
    private readonly HttpClient _httpClient;
    private readonly IIncomeExpensesItemService _itemService;

    public HttpConditionallyFixedExpenseDocumentClient(
        HttpClient httpClient,
        IIncomeExpensesItemService itemService)
    {
        _httpClient = httpClient;
        _itemService = itemService;
    }

    public async Task<IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"api/conditionally-fixed-expense-documents?year={year}&month={month}",
            cancellationToken);
        await EnsureSuccessOrThrowArgumentAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<ConditionallyFixedExpenseDocumentListItemDto>>(
            cancellationToken) ?? [];
    }

    public async Task<ConditionallyFixedExpenseDocumentDetailsDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"api/conditionally-fixed-expense-documents/{id}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ConditionallyFixedExpenseDocumentDetailsDto>(
            cancellationToken);
    }

    public async Task<ConditionallyFixedExpenseDocumentDetailsDto> CreateAsync(
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        var request = await CreateRequestAsync(model, cancellationToken);
        using var response = await _httpClient.PostAsJsonAsync(
            "api/conditionally-fixed-expense-documents",
            request,
            cancellationToken);
        await EnsureSuccessOrThrowArgumentAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<ConditionallyFixedExpenseDocumentDetailsDto>(
            cancellationToken) ?? throw new InvalidOperationException("Fixed expense service returned an empty document.");
    }

    public async Task<ConditionallyFixedExpenseDocumentDetailsDto?> UpdateAsync(
        ulong id,
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null)
    {
        var request = await CreateRequestAsync(model, cancellationToken);
        using var response = await _httpClient.PutAsJsonAsync(
            $"api/conditionally-fixed-expense-documents/{id}",
            request,
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessOrThrowArgumentAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<ConditionallyFixedExpenseDocumentDetailsDto>(
            cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync(
            $"api/conditionally-fixed-expense-documents/{id}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        response.EnsureSuccessStatusCode();
        return true;
    }

    private async Task<SaveDocumentContract> CreateRequestAsync(
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken)
    {
        var article = await _itemService.GetByIdAsync(model.ArticleId, cancellationToken)
            ?? throw new ArgumentException("Статья расходов не найдена.", nameof(model.ArticleId));
        if (article.IsFolder || article.TypeId != IncomeExpensesTypes.Expenses)
        {
            throw new ArgumentException(
                "Для условно-постоянного расхода нужна статья типа «Расход».",
                nameof(model.ArticleId));
        }

        return new SaveDocumentContract
        {
            OperationDate = model.OperationDate,
            ArticleId = model.ArticleId,
            ArticleName = article.Name,
            CharacteristicId = model.CharacteristicId,
            TotalAmount = model.TotalAmount,
            SubdivisionIds = model.SubdivisionIds
        };
    }

    private static async Task EnsureSuccessOrThrowArgumentAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(cancellationToken);
            throw new ArgumentException(error?.Error ?? "Некорректный запрос документа.");
        }

        response.EnsureSuccessStatusCode();
    }

    private sealed class SaveDocumentContract
    {
        public DateOnly OperationDate { get; set; }
        public int ArticleId { get; set; }
        public string ArticleName { get; set; } = string.Empty;
        public int CharacteristicId { get; set; }
        public decimal TotalAmount { get; set; }
        public List<int> SubdivisionIds { get; set; } = [];
    }

    private sealed record ErrorResponse(string? Error);
}
