using Api.Controllers;
using Economist.Data.Models;
using Economist.Data.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Api.Tests.Controllers;

public class SubdivisionControllerTests
{
    private readonly Mock<ISubdivisionService> _serviceMock;
    private readonly SubdivisionController _controller;

    public SubdivisionControllerTests()
    {
        _serviceMock = new Mock<ISubdivisionService>();
        _controller = new SubdivisionController(_serviceMock.Object);
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithItems()
    {
        var items = new List<SubdivisionDto>
        {
            new() { Id = 1, Name = "IT", CreatedAt = DateTime.UtcNow }
        };
        _serviceMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(items);

        var result = await _controller.GetAll(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(items, ok.Value);
    }

    [Fact]
    public async Task GetById_ReturnsOk_WhenFound()
    {
        var item = new SubdivisionDto { Id = 5, Name = "IT", CreatedAt = DateTime.UtcNow };
        _serviceMock.Setup(x => x.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        var result = await _controller.GetById(5, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(item, ok.Value);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenMissing()
    {
        _serviceMock.Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync((SubdivisionDto?)null);

        var result = await _controller.GetById(999, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var model = new SaveSubdivisionDto { Name = "Finance" };
        var created = new SubdivisionDto { Id = 10, Name = "Finance", CreatedAt = DateTime.UtcNow };
        _serviceMock.Setup(x => x.CreateAsync(model, It.IsAny<CancellationToken>())).ReturnsAsync(created);

        var result = await _controller.Create(model, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(SubdivisionController.GetById), createdResult.ActionName);
        Assert.Same(created, createdResult.Value);
    }

    [Fact]
    public async Task Update_ReturnsOk_WhenFound()
    {
        var model = new SaveSubdivisionDto { Name = "Updated" };
        var updated = new SubdivisionDto { Id = 3, Name = "Updated", CreatedAt = DateTime.UtcNow };
        _serviceMock.Setup(x => x.UpdateAsync(3, model, It.IsAny<CancellationToken>())).ReturnsAsync(updated);

        var result = await _controller.Update(3, model, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(updated, ok.Value);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenMissing()
    {
        var model = new SaveSubdivisionDto { Name = "Updated" };
        _serviceMock.Setup(x => x.UpdateAsync(999, model, It.IsAny<CancellationToken>())).ReturnsAsync((SubdivisionDto?)null);

        var result = await _controller.Update(999, model, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent_WhenDeleted()
    {
        _serviceMock.Setup(x => x.DeleteAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _controller.Delete(4, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_WhenMissing()
    {
        _serviceMock.Setup(x => x.DeleteAsync(404, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await _controller.Delete(404, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }
}
