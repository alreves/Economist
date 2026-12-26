using System.Net;
using System.Net.Http.Json;
using Api.Tests.Integration;
using Economist.Data.Models;
using Economist.Data.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Api.Tests.Controllers;

public class SubdivisionControllerTests : IClassFixture<SubdivisionControllerTestFactory>, IDisposable
{
    private readonly Mock<ISubdivisionService> _service;
    private readonly HttpClient _client;

    public SubdivisionControllerTests(SubdivisionControllerTestFactory factory)
    {
        _service = factory.Service;
        _service.Reset();
        _client = factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithItems()
    {
        var items = new List<SubdivisionDto>
        {
            new() { Id = 1, Name = "IT", CreatedAt = DateTime.UtcNow }
        };
        _service
            .Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);

        var response = await _client.GetAsync("/api/subdivision");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var actual = await response.Content.ReadFromJsonAsync<List<SubdivisionDto>>();
        Assert.NotNull(actual);
        var item = Assert.Single(actual!);
        Assert.Equal(items[0].Id, item.Id);
        Assert.Equal(items[0].Name, item.Name);
    }

    [Fact]
    public async Task GetById_ReturnsOk_WhenFound()
    {
        var item = new SubdivisionDto { Id = 5, Name = "IT", CreatedAt = DateTime.UtcNow };
        _service
            .Setup(x => x.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        var response = await _client.GetAsync("/api/subdivision/5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var actual = await response.Content.ReadFromJsonAsync<SubdivisionDto>();
        Assert.NotNull(actual);
        Assert.Equal(item.Id, actual!.Id);
        Assert.Equal(item.Name, actual.Name);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenMissing()
    {
        _service
            .Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SubdivisionDto?)null);

        var response = await _client.GetAsync("/api/subdivision/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        _service.Verify(
            x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var model = new SaveSubdivisionDto { Name = "Finance" };
        var created = new SubdivisionDto { Id = 10, Name = "Finance", CreatedAt = DateTime.UtcNow };
        _service
            .Setup(x => x.CreateAsync(
                It.Is<SaveSubdivisionDto>(dto => dto.Name == "Finance"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        var response = await _client.PostAsJsonAsync("/api/subdivision", model);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/api/Subdivision/10", response.Headers.Location.AbsolutePath, ignoreCase: true);
        var actual = await response.Content.ReadFromJsonAsync<SubdivisionDto>();
        Assert.NotNull(actual);
        Assert.Equal(created.Id, actual!.Id);
        Assert.Equal(created.Name, actual.Name);
    }

    [Fact]
    public async Task Update_ReturnsOk_WhenFound()
    {
        var model = new SaveSubdivisionDto { Name = "Updated" };
        var updated = new SubdivisionDto { Id = 3, Name = "Updated", CreatedAt = DateTime.UtcNow };
        _service
            .Setup(x => x.UpdateAsync(
                3,
                It.Is<SaveSubdivisionDto>(dto => dto.Name == "Updated"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(updated);

        var response = await _client.PutAsJsonAsync("/api/subdivision/3", model);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var actual = await response.Content.ReadFromJsonAsync<SubdivisionDto>();
        Assert.NotNull(actual);
        Assert.Equal(updated.Id, actual!.Id);
        Assert.Equal(updated.Name, actual.Name);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenMissing()
    {
        var model = new SaveSubdivisionDto { Name = "Updated" };
        _service
            .Setup(x => x.UpdateAsync(
                999,
                It.IsAny<SaveSubdivisionDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((SubdivisionDto?)null);

        var response = await _client.PutAsJsonAsync("/api/subdivision/999", model);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        _service.Verify(
            x => x.UpdateAsync(
                999,
                It.IsAny<SaveSubdivisionDto>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent_WhenDeleted()
    {
        _service
            .Setup(x => x.DeleteAsync(4, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var response = await _client.DeleteAsync("/api/subdivision/4");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_WhenMissing()
    {
        _service
            .Setup(x => x.DeleteAsync(404, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var response = await _client.DeleteAsync("/api/subdivision/404");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        _service.Verify(
            x => x.DeleteAsync(404, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}

public sealed class SubdivisionControllerTestFactory : ApiTestFactory
{
    public Mock<ISubdivisionService> Service { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ISubdivisionService>();
            services.AddSingleton(Service.Object);
        });
    }
}
