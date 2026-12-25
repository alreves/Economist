using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Tests;

public class SubdivisionCharacteristicDocumentServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly SubdivisionCharacteristicDocumentService _documentService;
    private readonly SubdivisionCharacteristicRegisterService _registerService;

    public SubdivisionCharacteristicDocumentServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _documentService = new SubdivisionCharacteristicDocumentService(_dbContext);
        _registerService = new SubdivisionCharacteristicRegisterService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAsync_StoreDocumentLinesAndRegisterEntriesAtomically()
    {
        var subdivision = AddSubdivision("Главный корпус");
        var area = AddCharacteristic("Площадь", "м²");
        var floors = AddCharacteristic("Этажность", null);
        await _dbContext.SaveChangesAsync();

        var created = await _documentService.CreateAsync(
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = new DateOnly(2026, 1, 1),
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = subdivision.Id,
                        CharacteristicId = area.Id,
                        Value = 1250.75m
                    },
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = subdivision.Id,
                        CharacteristicId = floors.Id,
                        Value = 4m
                    }
                ]
            },
            createdBy: "Иван Петров");

        Assert.Equal(2, created.Lines.Count);
        Assert.Equal("Иван Петров", created.CreatedBy);
        Assert.Null(created.UpdatedBy);
        var entries = await _dbContext.SubdivisionCharacteristicRegisterEntries
            .AsNoTracking()
            .OrderBy(x => x.CharacteristicId)
            .ToListAsync();

        Assert.Equal(2, entries.Count);
        Assert.Contains(
            entries,
            x => x.CharacteristicId == area.Id && x.Value == 1250.75m && x.Unit == "м²");
        Assert.Contains(entries, x => x.CharacteristicId == floors.Id && x.Value == 4m);
        Assert.All(entries, x => Assert.Equal(new DateOnly(2026, 1, 1), x.EffectiveDate));
    }

    [Fact]
    public async Task RegisterAsOfDate_ReturnsLatestValueNotLaterThanDate()
    {
        var subdivision = AddSubdivision("Корпус");
        var area = AddCharacteristic("Площадь", "м²");
        await _dbContext.SaveChangesAsync();

        await CreateDocumentAsync(subdivision.Id, area.Id, new DateOnly(2026, 1, 1), 1000m);
        await CreateDocumentAsync(subdivision.Id, area.Id, new DateOnly(2026, 3, 1), 1100m);
        await CreateDocumentAsync(subdivision.Id, area.Id, new DateOnly(2026, 12, 1), 1200m);

        var february = await _registerService.GetAsync(new DateOnly(2026, 2, 15));
        var november = await _registerService.GetAsync(new DateOnly(2026, 11, 30));
        var december = await _registerService.GetAsync(new DateOnly(2026, 12, 1));

        Assert.Equal(1000m, Assert.Single(february).Value);
        Assert.Equal(1100m, Assert.Single(november).Value);
        Assert.Equal(1200m, Assert.Single(december).Value);
    }

    [Fact]
    public async Task UpdateAsync_ChangesDateAndValueAndSynchronizesRegister()
    {
        var subdivision = AddSubdivision("Корпус");
        var area = AddCharacteristic("Площадь", "м²");
        await _dbContext.SaveChangesAsync();
        var created = await CreateDocumentAsync(
            subdivision.Id,
            area.Id,
            new DateOnly(2026, 1, 1),
            1000m,
            "Иван Петров");
        var lineId = Assert.Single(created.Lines).Id;

        var updated = await _documentService.UpdateAsync(
            created.Id,
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = new DateOnly(2026, 2, 1),
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        Id = lineId,
                        SubdivisionId = subdivision.Id,
                        CharacteristicId = area.Id,
                        Value = 1080.5m
                    }
                ]
            },
            updatedBy: "Мария Иванова");

        Assert.NotNull(updated);
        Assert.Equal(new DateOnly(2026, 2, 1), updated!.EffectiveDate);
        Assert.Equal("Иван Петров", updated.CreatedBy);
        Assert.Equal("Мария Иванова", updated.UpdatedBy);
        var entry = Assert.Single(await _dbContext.SubdivisionCharacteristicRegisterEntries
            .AsNoTracking()
            .ToListAsync());
        Assert.Equal(lineId, entry.DocumentLineId);
        Assert.Equal(new DateOnly(2026, 2, 1), entry.EffectiveDate);
        Assert.Equal(1080.5m, entry.Value);
        Assert.NotNull(entry.UpdatedAt);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenValueForPairAndDateAlreadyExists()
    {
        var subdivision = AddSubdivision("Корпус");
        var area = AddCharacteristic("Площадь", "м²");
        await _dbContext.SaveChangesAsync();
        await CreateDocumentAsync(subdivision.Id, area.Id, new DateOnly(2026, 1, 1), 1000m);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateDocumentAsync(subdivision.Id, area.Id, new DateOnly(2026, 1, 1), 1100m));

        Assert.Single(await _dbContext.SubdivisionCharacteristicRegisterEntries.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task DeleteAsync_RemovesDocumentLinesAndRegisterEntries()
    {
        var subdivision = AddSubdivision("Корпус");
        var area = AddCharacteristic("Площадь", "м²");
        await _dbContext.SaveChangesAsync();
        var created = await CreateDocumentAsync(
            subdivision.Id,
            area.Id,
            new DateOnly(2026, 1, 1),
            1000m);

        var deleted = await _documentService.DeleteAsync(created.Id);

        Assert.True(deleted);
        Assert.Empty(await _dbContext.SubdivisionCharacteristicDocuments.ToListAsync());
        Assert.Empty(await _dbContext.SubdivisionCharacteristicDocumentLines.ToListAsync());
        Assert.Empty(await _dbContext.SubdivisionCharacteristicRegisterEntries.ToListAsync());
    }

    private async Task<SubdivisionCharacteristicDocumentDto> CreateDocumentAsync(
        int subdivisionId,
        int characteristicId,
        DateOnly effectiveDate,
        decimal value,
        string? createdBy = null)
    {
        return await _documentService.CreateAsync(
            new SaveSubdivisionCharacteristicDocumentDto
            {
                EffectiveDate = effectiveDate,
                Lines =
                [
                    new SaveSubdivisionCharacteristicDocumentLineDto
                    {
                        SubdivisionId = subdivisionId,
                        CharacteristicId = characteristicId,
                        Value = value
                    }
                ]
            },
            createdBy: createdBy);
    }

    private Subdivision AddSubdivision(string name)
    {
        var subdivision = new Subdivision { Name = name, CreatedAt = DateTime.UtcNow };
        _dbContext.Subdivisions.Add(subdivision);
        return subdivision;
    }

    private SubdivisionCharacteristic AddCharacteristic(string name, string? unit)
    {
        var characteristic = new SubdivisionCharacteristic
        {
            Name = name,
            Unit = unit,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.SubdivisionCharacteristics.Add(characteristic);
        return characteristic;
    }
}
