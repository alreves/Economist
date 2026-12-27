using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using Register.Api.Services;
using Register.DataAccess;

namespace Register.Api.Tests;

public class RegisterProjectionApplierTests : IDisposable
{
    private readonly RegisterDbContext _dbContext;
    private readonly RegisterProjectionApplier _applier;

    public RegisterProjectionApplierTests()
    {
        var options = new DbContextOptionsBuilder<RegisterDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new RegisterDbContext(options);
        _applier = new RegisterProjectionApplier(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task ApplyAsync_CreatesAndReplacesDocumentProjection()
    {
        await _applier.ApplyAsync(CreateEvent(version: 10, lines:
        [
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 600m),
            new RegisterDocumentLine(11, "ССХ", 5, "Аренда", 2, 400m)
        ]));

        Assert.Equal(2, await _dbContext.Entries.CountAsync());
        Assert.Equal(1000m, (await _dbContext.Entries.ToListAsync()).Sum(x => x.Amount));

        await _applier.ApplyAsync(CreateEvent(version: 11, lines:
        [
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 1200m)
        ]));

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(1200m, entry.Amount);
        var state = Assert.Single(await _dbContext.ProjectionStates.ToListAsync());
        Assert.Equal(11, state.LastVersion);
    }

    [Fact]
    public async Task ApplyAsync_IgnoresDuplicatesAndOlderVersions()
    {
        var newer = CreateEvent(version: 20, lines:
        [
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 900m)
        ]);
        await _applier.ApplyAsync(newer);
        await _applier.ApplyAsync(newer);
        await _applier.ApplyAsync(CreateEvent(version: 19, lines:
        [
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 100m)
        ]));

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(900m, entry.Amount);
        var state = Assert.Single(await _dbContext.ProjectionStates.ToListAsync());
        Assert.Equal(newer.EventId, state.LastEventId);
    }

    [Fact]
    public async Task ApplyAsync_RemovesEntriesWhenDocumentIsDeleted()
    {
        await _applier.ApplyAsync(CreateEvent(version: 30, lines:
        [
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 900m)
        ]));

        await _applier.ApplyAsync(CreateEvent(version: 31, lines: [], deleted: true));

        Assert.Empty(await _dbContext.Entries.ToListAsync());
        var state = Assert.Single(await _dbContext.ProjectionStates.ToListAsync());
        Assert.Equal(31, state.LastVersion);
    }

    private static RegisterDocumentChangedEvent CreateEvent(
        long version,
        IReadOnlyList<RegisterDocumentLine> lines,
        bool deleted = false) => new(
            Guid.NewGuid(),
            "ConditionallyFixedExpense",
            36028797018963969,
            "УП000001",
            version,
            deleted,
            new DateOnly(2026, 1, 15),
            lines,
            DateTime.UtcNow);
}
