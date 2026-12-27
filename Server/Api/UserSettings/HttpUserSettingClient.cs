using System.Net;
using System.Net.Http.Json;
using System.Text;
using Economist.Data.Models;
using Economist.Data.UserSettings;

namespace Api.UserSettings;

public sealed class HttpUserSettingClient : IUserSettingClient
{
    private readonly HttpClient _httpClient;

    public HttpUserSettingClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<UserSettingDto>> GetAllAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            "api/user-settings",
            cancellationToken);
        await EnsureSuccessOrThrowArgumentAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<UserSettingDto>>(
            cancellationToken) ?? [];
    }

    public async Task<UserSettingDto?> GetAsync(
        string userId,
        string key,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            KeyPath(key),
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessOrThrowArgumentAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<UserSettingDto>(
            cancellationToken);
    }

    public async Task<UserSettingDto> SetAsync(
        string userId,
        string key,
        string value,
        CancellationToken cancellationToken = default)
    {
        using var content = new StringContent(value, Encoding.UTF8, "application/json");
        using var response = await _httpClient.PutAsync(
            KeyPath(key),
            content,
            cancellationToken);
        await EnsureSuccessOrThrowArgumentAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<UserSettingDto>(
            cancellationToken)
            ?? throw new InvalidOperationException("User settings service returned an empty setting.");
    }

    public async Task<bool> DeleteAsync(
        string userId,
        string key,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync(
            KeyPath(key),
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        await EnsureSuccessOrThrowArgumentAsync(response, cancellationToken);
        return true;
    }

    private static string KeyPath(string key) =>
        $"api/user-settings/{Uri.EscapeDataString(key)}";

    private static async Task EnsureSuccessOrThrowArgumentAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(
                cancellationToken);
            throw new ArgumentException(error?.Error ?? "Некорректный запрос настройки.");
        }

        response.EnsureSuccessStatusCode();
    }

    private sealed record ErrorResponse(string? Error);
}
