using System.Net;
using System.Net.Http.Json;
using Economist.Data.Models;
using Economist.Data.Register;

namespace Api.Register;

public class HttpIncomeExpensesRegisterClient : IIncomeExpensesRegisterClient
{
    private readonly HttpClient _httpClient;

    public HttpIncomeExpensesRegisterClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<IncomeExpensesRegisterEntryDto>> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        CancellationToken cancellationToken = default)
    {
        var subdivisionQuery = subdivisionId is null
            ? string.Empty
            : $"&subdivisionId={subdivisionId.Value}";
        using var response = await _httpClient.GetAsync(
            $"api/register/entries?year={year}&month={month}{subdivisionQuery}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(
                cancellationToken);
            throw new ArgumentException(error?.Error ?? "Некорректный запрос регистра.");
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<IncomeExpensesRegisterEntryDto>>(
            cancellationToken) ?? [];
    }

    public async Task<IncomeExpensesRegisterEntryDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"api/register/entries/{id}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<IncomeExpensesRegisterEntryDto>(
            cancellationToken);
    }

    private sealed record ErrorResponse(string? Error);
}
