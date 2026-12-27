using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Economist.Data.Models;

namespace Api.Tests.Integration;

public class SubdivisionTaskPerformanceEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public SubdivisionTaskPerformanceEndpointsTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Document_CrudMaintainsMonthlyRecipientsAndAudit()
    {
        var executor = await CreateSubdivisionAsync("Лаборатория " + Guid.NewGuid().ToString("N"));
        var therapy = await CreateSubdivisionAsync("Терапия " + Guid.NewGuid().ToString("N"));
        var surgery = await CreateSubdivisionAsync("Хирургия " + Guid.NewGuid().ToString("N"));

        var createResponse = await _client.PostAsJsonAsync(
            "/api/subdivision-task-performance-documents",
            new SaveSubdivisionTaskPerformanceDocumentDto
            {
                ExecutorSubdivisionId = executor.Id,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [therapy.Id, surgery.Id]
            });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content
            .ReadFromJsonAsync<SubdivisionTaskPerformanceDocumentDto>();
        Assert.NotNull(created);
        Assert.StartsWith("ЗД", created!.DocumentNumber);
        Assert.Equal(2, created!.Recipients.Count);
        Assert.Equal("test-user", created.CreatedBy);
        Assert.Null(created.UpdatedBy);

        var recentSubdivisions = await _client.GetFromJsonAsync<List<SubdivisionDto>>(
            "/api/subdivision-task-performance-documents/recent-subdivisions?limit=5");
        Assert.NotNull(recentSubdivisions);
        Assert.Contains(recentSubdivisions!, x => x.Id == executor.Id);
        Assert.Contains(recentSubdivisions!, x => x.Id == therapy.Id);
        Assert.Contains(recentSubdivisions!, x => x.Id == surgery.Id);

        var duplicateResponse = await _client.PostAsJsonAsync(
            "/api/subdivision-task-performance-documents",
            new SaveSubdivisionTaskPerformanceDocumentDto
            {
                ExecutorSubdivisionId = executor.Id,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [therapy.Id]
            });
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        var monthDocuments = await _client.GetFromJsonAsync<List<SubdivisionTaskPerformanceDocumentListItemDto>>(
            "/api/subdivision-task-performance-documents?year=2026&month=12");
        Assert.NotNull(monthDocuments);
        Assert.Contains(monthDocuments!, x => x.Id == created.Id);
        Assert.Equal(2, monthDocuments!.Single(x => x.Id == created.Id).RecipientCount);

        var taskWorkspace = await _client.GetAsync(
            "/api/workspaces/subdivision-task-performance?year=2026&month=12");
        taskWorkspace.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(await taskWorkspace.Content.ReadAsStringAsync()))
        {
            Assert.True(json.RootElement.TryGetProperty("documents", out var workspaceDocuments));
            foreach (var document in workspaceDocuments.EnumerateArray())
            {
                Assert.False(document.TryGetProperty("createdBy", out _));
                Assert.False(document.TryGetProperty("updatedBy", out _));
            }
            Assert.False(json.RootElement.TryGetProperty("subdivisions", out _));
            Assert.False(json.RootElement.TryGetProperty("recentSubdivisions", out _));
        }

        var taskForm = await _client.GetAsync(
            $"/api/workspaces/subdivision-task-performance/form?id={created.Id}");
        taskForm.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(await taskForm.Content.ReadAsStringAsync()))
        {
            Assert.Equal("test-user", json.RootElement.GetProperty("createdBy").GetString());
            Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("updatedBy").ValueKind);
            Assert.Equal(2, json.RootElement.GetProperty("recipients").GetArrayLength());
            Assert.True(json.RootElement.GetProperty("subdivisions").GetArrayLength() > 0);
        }

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/subdivision-task-performance-documents/{created.Id}",
            new SaveSubdivisionTaskPerformanceDocumentDto
            {
                ExecutorSubdivisionId = executor.Id,
                PeriodMonth = new DateOnly(2026, 11, 1),
                RecipientSubdivisionIds = [therapy.Id]
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content
            .ReadFromJsonAsync<SubdivisionTaskPerformanceDocumentDto>();
        Assert.NotNull(updated);
        Assert.Equal(new DateOnly(2026, 11, 1), updated!.PeriodMonth);
        Assert.Equal("test-user", updated.CreatedBy);
        Assert.Equal("test-user", updated.UpdatedBy);
        Assert.Single(updated.Recipients);

        var updatedTaskForm = await _client.GetAsync(
            $"/api/workspaces/subdivision-task-performance/form?id={created.Id}");
        updatedTaskForm.EnsureSuccessStatusCode();
        using (var json = JsonDocument.Parse(await updatedTaskForm.Content.ReadAsStringAsync()))
        {
            Assert.Equal("test-user", json.RootElement.GetProperty("createdBy").GetString());
            Assert.Equal("test-user", json.RootElement.GetProperty("updatedBy").GetString());
        }

        var deleteRecipientResponse = await _client.DeleteAsync($"/api/subdivision/{therapy.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteRecipientResponse.StatusCode);

        var deleteDocumentResponse = await _client.DeleteAsync(
            $"/api/subdivision-task-performance-documents/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteDocumentResponse.StatusCode);

        var deleteRecipientAfterCleanup = await _client.DeleteAsync($"/api/subdivision/{therapy.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRecipientAfterCleanup.StatusCode);
    }

    [Fact]
    public async Task CreateDocument_WithExecutorAsRecipient_ReturnsBadRequest()
    {
        var executor = await CreateSubdivisionAsync("Лаборатория " + Guid.NewGuid().ToString("N"));

        var response = await _client.PostAsJsonAsync(
            "/api/subdivision-task-performance-documents",
            new SaveSubdivisionTaskPerformanceDocumentDto
            {
                ExecutorSubdivisionId = executor.Id,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [executor.Id]
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<SubdivisionDto> CreateSubdivisionAsync(string name)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/subdivision",
            new SaveSubdivisionDto { Name = name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SubdivisionDto>())!;
    }
}
