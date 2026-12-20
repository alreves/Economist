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
}
