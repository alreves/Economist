using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Tests;

public class SubdivisionServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly SubdivisionService _service;

    public SubdivisionServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _service = new SubdivisionService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEmpty_WhenNoSubdivisions()
    {
        var result = await _service.GetAllAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsSubdivisionsOrderedByName()
    {
        _dbContext.Subdivisions.AddRange(
            new Subdivision { Name = "Zeta", CreatedAt = DateTime.UtcNow },
            new Subdivision { Name = "Alpha", CreatedAt = DateTime.UtcNow });
        await _dbContext.SaveChangesAsync();

        var result = await _service.GetAllAsync();

        Assert.Equal(["Alpha", "Zeta"], result.Select(x => x.Name));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsSubdivision_WhenExists()
    {
        var entity = new Subdivision { Name = "IT", Description = "IT dept", CreatedAt = DateTime.UtcNow };
        _dbContext.Subdivisions.Add(entity);
        await _dbContext.SaveChangesAsync();

        var result = await _service.GetByIdAsync(entity.Id);

        Assert.NotNull(result);
        Assert.Equal(entity.Id, result.Id);
        Assert.Equal("IT", result.Name);
        Assert.Equal("IT dept", result.Description);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotExists()
    {
        var result = await _service.GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_PersistsSubdivision()
    {
        var created = await _service.CreateAsync(new SaveSubdivisionDto { Name = "Finance", Description = "Fin dept" });

        Assert.True(created.Id > 0);
        Assert.Equal("Finance", created.Name);
        Assert.Equal("Fin dept", created.Description);
        Assert.NotEqual(default, created.CreatedAt);
        Assert.Null(created.UpdatedAt);

        var stored = await _dbContext.Subdivisions.FindAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal("Finance", stored!.Name);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingSubdivision()
    {
        var entity = new Subdivision { Name = "Old", Description = "old", CreatedAt = DateTime.UtcNow };
        _dbContext.Subdivisions.Add(entity);
        await _dbContext.SaveChangesAsync();

        var updated = await _service.UpdateAsync(entity.Id, new SaveSubdivisionDto { Name = "New", Description = "new" });

        Assert.NotNull(updated);
        Assert.Equal("New", updated!.Name);
        Assert.Equal("new", updated.Description);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNull_WhenNotExists()
    {
        var result = await _service.UpdateAsync(12345, new SaveSubdivisionDto { Name = "X" });

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_RemovesExistingSubdivision()
    {
        var entity = new Subdivision { Name = "ToDelete", CreatedAt = DateTime.UtcNow };
        _dbContext.Subdivisions.Add(entity);
        await _dbContext.SaveChangesAsync();

        var deleted = await _service.DeleteAsync(entity.Id);

        Assert.True(deleted);
        Assert.Null(await _dbContext.Subdivisions.FindAsync(entity.Id));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenNotExists()
    {
        var deleted = await _service.DeleteAsync(777);

        Assert.False(deleted);
    }

    [Fact]
    public async Task Hierarchy_NavigatesChildrenAndBuildsPath()
    {
        var root = await _service.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Корпуса",
            IsFolder = true
        });
        var childFolder = await _service.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Хирургический корпус",
            IsFolder = true,
            ParentId = root.Id
        });
        var department = await _service.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Операционный блок",
            ParentId = childFolder.Id
        });

        var rootChildren = await _service.GetChildrenAsync(null);
        var folderChildren = await _service.GetChildrenAsync(childFolder.Id);
        var path = await _service.GetPathAsync(department.Id);

        Assert.Equal(root.Id, Assert.Single(rootChildren).Id);
        Assert.Equal(department.Id, Assert.Single(folderChildren).Id);
        Assert.Equal(["Корпуса", "Хирургический корпус", "Операционный блок"], path!.Select(x => x.Name));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenParentIsNotFolder()
    {
        var department = await _service.CreateAsync(new SaveSubdivisionDto { Name = "Терапия" });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveSubdivisionDto
            {
                Name = "Кабинет",
                IsFolder = true,
                ParentId = department.Id
            }));
    }

    [Fact]
    public async Task UpdateAsync_Throws_WhenFolderMovesInsideDescendant()
    {
        var root = await _service.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Корпуса",
            IsFolder = true
        });
        var child = await _service.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Корпус 1",
            IsFolder = true,
            ParentId = root.Id
        });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateAsync(root.Id, new SaveSubdivisionDto
            {
                Name = root.Name,
                IsFolder = true,
                ParentId = child.Id
            }));
    }

    [Fact]
    public async Task DeleteAsync_RemovesFolderWithNestedElements()
    {
        var folder = await _service.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Корпуса",
            IsFolder = true
        });
        var department = await _service.CreateAsync(new SaveSubdivisionDto
        {
            Name = "Терапия",
            ParentId = folder.Id
        });

        var deleted = await _service.DeleteAsync(folder.Id);

        Assert.True(deleted);
        Assert.Null(await _dbContext.Subdivisions.FindAsync(department.Id));
    }
}
