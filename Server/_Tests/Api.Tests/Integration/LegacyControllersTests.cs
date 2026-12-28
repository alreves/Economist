using System.Net;

namespace Api.Tests.Integration;

public class LegacyControllersTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public LegacyControllersTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Theory]
    [InlineData("/api/subdivision")]
    [InlineData("/api/subdivision-characteristics")]
    [InlineData("/api/subdivision-characteristic-documents")]
    [InlineData("/api/subdivision-characteristic-register")]
    [InlineData("/api/income-expenses-items")]
    [InlineData("/api/conditionally-fixed-expense-documents")]
    [InlineData("/api/income-expenses-register")]
    [InlineData("/api/user-settings")]
    [InlineData("/api/workspaces/subdivision-hierarchy")]
    [InlineData("/api/workspaces/income-expenses-items")]
    [InlineData("/api/workspaces/income-expenses-register")]
    [InlineData("/api/workspaces/subdivision-characteristics")]
    [InlineData("/api/workspaces/subdivision-characteristics/documents/form")]
    [InlineData("/api/workspaces/conditionally-fixed-expenses")]
    [InlineData("/api/workspaces/conditionally-fixed-expenses/form")]
    [InlineData("/api/subdivision-task-performance-documents")]
    [InlineData("/api/workspaces/subdivision-task-performance")]
    [InlineData("/api/workspaces/subdivision-task-performance/form")]
    [InlineData("/api/income-expenses-inputs")]
    [InlineData("/api/workspaces/income-expenses")]
    [InlineData("/api/workspaces/income-expenses/form")]
    public async Task RemovedFacadeRoute_ReturnsNotFound(string route)
    {
        var response = await _client.GetAsync(route);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
