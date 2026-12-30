using System.Text.Json;
using Economist.Documents;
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
            cancellationToken: CancellationToken.None);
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

    [Fact]
    public async Task SubdivisionService_AllowsSameNameForGroupAndItemButRejectsSameKindDuplicates()
    {
        var group = await _subdivisionService.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Кардиология",
            IsFolder = true
        });

        var subdivision = await _subdivisionService.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Кардиология",
            IsFolder = false,
            ParentId = group.Id
        });

        Assert.True(group.IsFolder);
        Assert.False(subdivision.IsFolder);
        Assert.Equal(group.Name, subdivision.Name);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _subdivisionService.CreateAsync(new SaveSubdivisionDto
            {
                Name = " кардиология ",
                IsFolder = true
            }));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _subdivisionService.CreateAsync(new SaveSubdivisionDto
            {
                Name = "Кардиология",
                IsFolder = false,
                ParentId = null
            }));
    }

    [Fact]
    public async Task DocumentList_SortsByNumberAndDateAndRejectsSubdivision()
    {
        var firstSubdivision = await _subdivisionService.CreateAsync(
            new SaveSubdivisionDto { Name = "Яблоко" });
        var secondSubdivision = await _subdivisionService.CreateAsync(
            new SaveSubdivisionDto { Name = "Абрикос" });
        var characteristic = await _characteristicService.CreateAsync(
            new SaveSubdivisionCharacteristicDto { Name = "Площадь" });
        var first = await _documentService.CreateAsync(
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = new DateOnly(2026, 1, 10),
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = firstSubdivision.Id,
                        CharacteristicId = characteristic.Id,
                        Value = 1m
                    }
                ]
            });
        var second = await _documentService.CreateAsync(
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = new DateOnly(2026, 1, 5),
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = secondSubdivision.Id,
                        CharacteristicId = characteristic.Id,
                        Value = 1m
                    }
                ]
            });

        var byNumber = await _documentService.GetListAsync(
            sortBy: DocumentListSortField.Number,
            sortDirection: DocumentSortDirection.Ascending);
        var byDate = await _documentService.GetListAsync(
            sortBy: DocumentListSortField.Date,
            sortDirection: DocumentSortDirection.Ascending);
        Assert.Equal([first.Id, second.Id], byNumber.Select(x => x.Id));
        Assert.Equal([second.Id, first.Id], byDate.Select(x => x.Id));
        await Assert.ThrowsAsync<ArgumentException>(() => _documentService.GetListAsync(
            sortBy: DocumentListSortField.Subdivision,
            sortDirection: DocumentSortDirection.Ascending));
    }

    [Fact]
    public async Task CharacteristicRegister_SortsByDateAndSubdivision()
    {
        var firstSubdivision = await _subdivisionService.CreateAsync(
            new SaveSubdivisionDto { Name = "Яблоко" });
        var secondSubdivision = await _subdivisionService.CreateAsync(
            new SaveSubdivisionDto { Name = "Абрикос" });
        var characteristic = await _characteristicService.CreateAsync(
            new SaveSubdivisionCharacteristicDto { Name = "Площадь" });
        await _documentService.CreateAsync(new SaveSubdivisionCharacteristicDocumentDto
        {
            EffectiveDate = new DateOnly(2026, 1, 10),
            Lines =
            [
                new SaveSubdivisionCharacteristicDocumentLineDto
                {
                    SubdivisionId = firstSubdivision.Id,
                    CharacteristicId = characteristic.Id,
                    Value = 1m
                }
            ]
        });
        await _documentService.CreateAsync(new SaveSubdivisionCharacteristicDocumentDto
        {
            EffectiveDate = new DateOnly(2026, 1, 5),
            Lines =
            [
                new SaveSubdivisionCharacteristicDocumentLineDto
                {
                    SubdivisionId = secondSubdivision.Id,
                    CharacteristicId = characteristic.Id,
                    Value = 2m
                }
            ]
        });
        var register = new SubdivisionCharacteristicRegisterService(_dbContext);

        var byDate = await register.GetAsync(
            sortBy: RegisterListSortField.Date,
            sortDirection: DocumentSortDirection.Ascending);
        var bySubdivision = await register.GetAsync(
            sortBy: RegisterListSortField.Subdivision,
            sortDirection: DocumentSortDirection.Ascending);

        Assert.Equal(
            ["Абрикос", "Яблоко"],
            byDate.Select(x => x.SubdivisionName));
        Assert.Equal(
            ["Абрикос", "Яблоко"],
            bySubdivision.Select(x => x.SubdivisionName));
    }

    private static JsonDocument ToJson(object? value) =>
        JsonDocument.Parse(JsonSerializer.Serialize(value, JsonOptions));
}
