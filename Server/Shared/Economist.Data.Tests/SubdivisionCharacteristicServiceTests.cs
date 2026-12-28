using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Tests;

public class SubdivisionCharacteristicServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly SubdivisionCharacteristicService _service;

    public SubdivisionCharacteristicServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _service = new SubdivisionCharacteristicService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAndUpdate_PersistsNumericCharacteristicMetadata()
    {
        var created = await _service.CreateAsync(new SaveSubdivisionCharacteristicDto
        {
            Name = "  площадь  ",
            Unit = " м² "
        });

        Assert.Equal("площадь", created.Name);
        Assert.Equal("м²", created.Unit);

        var updated = await _service.UpdateAsync(created.Id, new SaveSubdivisionCharacteristicDto
        {
            Name = "Общая площадь",
            Unit = "кв. м"
        });

        Assert.NotNull(updated);
        Assert.Equal("Общая площадь", updated!.Name);
        Assert.Equal("кв. м", updated.Unit);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task DeleteAsync_Throws_WhenCharacteristicIsUsedInRegister()
    {
        var subdivision = new Subdivision { Name = "Корпус 1", CreatedAt = DateTime.UtcNow };
        var characteristic = new SubdivisionCharacteristic
        {
            Name = "Площадь",
            Unit = "м²",
            CreatedAt = DateTime.UtcNow
        };
        var document = new SubdivisionCharacteristicDocument
        {
            EffectiveDate = new DateOnly(2026, 1, 1),
            CreatedAt = DateTime.UtcNow
        };
        var line = new SubdivisionCharacteristicDocumentLine
        {
            Document = document,
            Subdivision = subdivision,
            Characteristic = characteristic,
            Value = 1200m
        };
        line.RegisterEntry = new SubdivisionCharacteristicRegisterEntry
        {
            DocumentLine = line,
            Subdivision = subdivision,
            Characteristic = characteristic,
            EffectiveDate = document.EffectiveDate,
            Value = line.Value,
            CreatedAt = DateTime.UtcNow
        };
        document.Lines.Add(line);
        _dbContext.SubdivisionCharacteristicDocuments.Add(document);
        await _dbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.DeleteAsync(characteristic.Id));
        Assert.NotNull(await _dbContext.SubdivisionCharacteristics.FindAsync(characteristic.Id));
    }
}
