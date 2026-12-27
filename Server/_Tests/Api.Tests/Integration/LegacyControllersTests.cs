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
    public async Task RemovedOrganizationControllerRoute_ReturnsNotFound(string route)
    {
        var response = await _client.GetAsync(route);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
