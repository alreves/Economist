using System.Net;
using System.Net.Http.Json;
using Economist.Data.FixedExpenses;
using Economist.Data.Models;

namespace Api.FixedExpenses;

public sealed class HttpConditionallyFixedExpenseDocumentClient
    : IConditionallyFixedExpenseDocumentClient
{
    private readonly HttpClient _httpClient;

    public HttpConditionallyFixedExpenseDocumentClient(
        HttpClient httpClient)
    {
        _httpClient = httpClient;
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
        var request = CreateRequest(model);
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
        var request = CreateRequest(model);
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

    private static SaveDocumentContract CreateRequest(
        SaveConditionallyFixedExpenseDocumentDto model) =>
        new()
        {
            OperationDate = model.OperationDate,
            ArticleId = model.ArticleId,
            CharacteristicId = model.CharacteristicId,
            TotalAmount = model.TotalAmount,
            SubdivisionIds = model.SubdivisionIds
        };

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
        public int CharacteristicId { get; set; }
        public decimal TotalAmount { get; set; }
        public List<int> SubdivisionIds { get; set; } = [];
    }

    private sealed record ErrorResponse(string? Error);
}
