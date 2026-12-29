using ActualServiceQuantitiesRegister.Api.Services;
using ActualServiceQuantitiesRegister.DataAccess;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantitiesRegister.Api.Tests;

public class ActualServiceQuantitiesRegisterProjectionApplierTests : IDisposable
{
    private readonly ActualServiceQuantitiesRegisterDbContext _dbContext;
    private readonly ActualServiceQuantitiesRegisterProjectionApplier _applier;

    public ActualServiceQuantitiesRegisterProjectionApplierTests()
    {
        var options = new DbContextOptionsBuilder<ActualServiceQuantitiesRegisterDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ActualServiceQuantitiesRegisterDbContext(options);
        _applier = new ActualServiceQuantitiesRegisterProjectionApplier(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task ApplyAsync_CreatesAndReplacesDocumentEntries()
    {
        await _applier.ApplyAsync(CreateEvent(
            version: 10,
            lines:
            [
                new ActualServiceQuantityRegisterLine(11, "Терапия", 1.25m),
                new ActualServiceQuantityRegisterLine(12, "Лаборатория", 2.75m)
            ]));

        Assert.Equal(2, await _dbContext.Entries.CountAsync());
        Assert.Equal(4m, (await _dbContext.Entries.ToListAsync()).Sum(x => x.Quantity));

        await _applier.ApplyAsync(CreateEvent(
            version: 11,
            lines:
            [
                new ActualServiceQuantityRegisterLine(11, "Терапия", 3.5m)
            ]));

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(3.5m, entry.Quantity);
        Assert.Equal("КУ000001", entry.SourceDocumentNumber);
        Assert.Equal("Хирургия", entry.SourceSubdivisionName);
        Assert.Equal("Перевязка", entry.ProvidedServiceName);
        var state = Assert.Single(await _dbContext.ProjectionStates.ToListAsync());
        Assert.Equal(11, state.LastVersion);
    }

    [Fact]
    public async Task ApplyAsync_IgnoresDuplicateAndOlderVersions()
    {
        var newer = CreateEvent(
            version: 20,
            lines: [new ActualServiceQuantityRegisterLine(11, "Терапия", 2m)]);
        await _applier.ApplyAsync(newer);
        await _applier.ApplyAsync(newer);
        await _applier.ApplyAsync(CreateEvent(
            version: 19,
            lines: [new ActualServiceQuantityRegisterLine(11, "Терапия", 999m)]));

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(2m, entry.Quantity);
        Assert.Equal(newer.EventId, Assert.Single(
            await _dbContext.ProjectionStates.ToListAsync()).LastEventId);
    }

    [Fact]
    public async Task ApplyAsync_RemovesEntriesWhenDocumentIsDeleted()
    {
        await _applier.ApplyAsync(CreateEvent(
            version: 30,
            lines: [new ActualServiceQuantityRegisterLine(11, "Терапия", 2m)]));

        await _applier.ApplyAsync(CreateEvent(version: 31, lines: [], deleted: true));

        Assert.Empty(await _dbContext.Entries.ToListAsync());
        Assert.Equal(31, Assert.Single(
            await _dbContext.ProjectionStates.ToListAsync()).LastVersion);
    }

    [Fact]
    public async Task ApplyAsync_RejectsInvalidEvent()
    {
        var invalid = CreateEvent(
            version: 40,
            lines: [new ActualServiceQuantityRegisterLine(11, "Терапия", 0m)]);

        await Assert.ThrowsAsync<InvalidDataException>(() => _applier.ApplyAsync(invalid));
        Assert.Empty(await _dbContext.Entries.ToListAsync());
        Assert.Empty(await _dbContext.ProjectionStates.ToListAsync());
    }

    private static ActualServiceQuantityRegisterChangedEvent CreateEvent(
        long version,
        IReadOnlyList<ActualServiceQuantityRegisterLine> lines,
        bool deleted = false) => new(
            Guid.NewGuid(),
            576460752303423489,
            "КУ000001",
            version,
            deleted,
            new DateOnly(2026, 12, 1),
            10,
            "Хирургия",
            4,
            "Перевязка",
            lines,
            DateTime.UtcNow);
}
