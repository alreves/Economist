using System.Net;
using System.Net.Http.Json;
using Economist.Data.Articles;
using Economist.Data.Models;

namespace Api.Articles;

public sealed class HttpIncomeExpensesItemClient : IIncomeExpensesItemClient
{
    private readonly HttpClient _httpClient;

    public HttpIncomeExpensesItemClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<IncomeExpensesItemDto>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        await _httpClient.GetFromJsonAsync<List<IncomeExpensesItemDto>>(
            "api/income-expenses-items",
            cancellationToken) ?? [];

    public async Task<IReadOnlyList<IncomeExpensesItemDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default)
    {
        var query = parentId is null ? string.Empty : $"?parentId={parentId.Value}";
        return await _httpClient.GetFromJsonAsync<List<IncomeExpensesItemDto>>(
            $"api/income-expenses-items/children{query}",
            cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<IncomeExpensesItemDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"api/income-expenses-items/{id}/path",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<IncomeExpensesItemDto>>(
            cancellationToken) ?? [];
    }

    public async Task<IncomeExpensesItemDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"api/income-expenses-items/{id}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<IncomeExpensesItemDto>(cancellationToken);
    }

    public async Task<IncomeExpensesItemDto> CreateAsync(
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/income-expenses-items",
            model,
            cancellationToken);
        await EnsureSuccessOrThrowArgumentAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<IncomeExpensesItemDto>(cancellationToken)
            ?? throw new InvalidOperationException("Article service returned an empty item.");
    }

    public async Task<IncomeExpensesItemDto?> UpdateAsync(
        int id,
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PutAsJsonAsync(
            $"api/income-expenses-items/{id}",
            model,
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessOrThrowArgumentAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<IncomeExpensesItemDto>(cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync(
            $"api/income-expenses-items/{id}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        response.EnsureSuccessStatusCode();
        return true;
    }

    private static async Task EnsureSuccessOrThrowArgumentAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(cancellationToken);
            throw new ArgumentException(error?.Error ?? "Некорректный запрос статьи.");
        }

        response.EnsureSuccessStatusCode();
    }

    private sealed record ErrorResponse(string? Error);
}
