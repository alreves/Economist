using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organization.Api.Controllers;
using Organization.Api.Models;
using Organization.Api.Services;
using Organization.DataAccess;

namespace Organization.Api.Tests;

public class WorkspaceTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly OrganizationDbContext _dbContext;
    private readonly SubdivisionService _subdivisionService;
    private readonly SubdivisionCharacteristicService _characteristicService;
    private readonly SubdivisionCharacteristicDocumentService _documentService;
    private readonly UiWorkspacesController _controller;

    public WorkspaceTests()
    {
        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new OrganizationDbContext(options);
        _subdivisionService = new SubdivisionService(_dbContext);
        _characteristicService = new SubdivisionCharacteristicService(_dbContext);
        _documentService = new SubdivisionCharacteristicDocumentService(_dbContext);
        _controller = new UiWorkspacesController(
            _subdivisionService,
            _characteristicService,
            _documentService,
            new SubdivisionCharacteristicRegisterService(_dbContext));
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CharacteristicWorkspace_ReturnsReadyRegisterAndFormDtos()
    {
        var folder = await _subdivisionService.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Корпуса",
            IsFolder = true
        });
        var subdivision = await _subdivisionService.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Гинекология",
            ParentId = folder.Id
        });
        var characteristic = await _characteristicService.CreateAsync(
            new SaveSubdivisionCharacteristicDto
            {
                Name = "Площадь",
                Unit = "м²"
            });
        var document = await _documentService.CreateAsync(
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = new DateOnly(2026, 1, 1),
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = subdivision.Id,
                        CharacteristicId = characteristic.Id,
                        Value = 500m
                    }
                ]
            },
            createdBy: "test-user");

        var hierarchyResult = await _controller.GetSubdivisionHierarchy(null, CancellationToken.None);
        using var hierarchy = ToJson(Assert.IsType<OkObjectResult>(hierarchyResult).Value);
        Assert.Equal(2, hierarchy.RootElement.GetProperty("all").GetArrayLength());

        var workspaceResult = await _controller.GetSubdivisionCharacteristics(
            new DateOnly(2026, 1, 15),
            null,
            null,
            false,
            CancellationToken.None);
        using var workspace = ToJson(Assert.IsType<OkObjectResult>(workspaceResult).Value);
        Assert.Equal(subdivision.Id, Assert.Single(
            workspace.RootElement.GetProperty("subdivisions").EnumerateArray()).GetProperty("id").GetInt32());
        Assert.Equal(500m, Assert.Single(
            workspace.RootElement.GetProperty("registerEntries").EnumerateArray()).GetProperty("value").GetDecimal());

        var formResult = await _controller.GetSubdivisionCharacteristicDocumentForm(
            document.Id,
            null,
            CancellationToken.None);
        using var form = ToJson(Assert.IsType<OkObjectResult>(formResult).Value);
        Assert.Equal(document.Id.ToString(), form.RootElement.GetProperty("id").GetString());
        Assert.Equal("test-user", form.RootElement.GetProperty("createdBy").GetString());
        Assert.Equal(1, form.RootElement.GetProperty("lines").GetArrayLength());
    }

    private static JsonDocument ToJson(object? value) =>
        JsonDocument.Parse(JsonSerializer.Serialize(value, JsonOptions));
}
