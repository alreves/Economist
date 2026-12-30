using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using Register.Api.Services;
using Register.DataAccess;
using System.Text.Json;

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
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 600m, 1),
            new RegisterDocumentLine(11, "ССХ", 5, "Аренда", 2, 400m, 1)
        ]));

        Assert.Equal(2, await _dbContext.Entries.CountAsync());
        Assert.Equal(1000m, (await _dbContext.Entries.ToListAsync()).Sum(x => x.Amount));
        Assert.All(
            await _dbContext.Entries.ToListAsync(),
            entry => Assert.Equal(1, entry.IncomeExpenseKindId));

        await _applier.ApplyAsync(CreateEvent(version: 11, lines:
        [
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 1200m, 1)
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
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 900m, 1)
        ]);
        await _applier.ApplyAsync(newer);
        await _applier.ApplyAsync(newer);
        await _applier.ApplyAsync(CreateEvent(version: 19, lines:
        [
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 100m, 1)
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
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 900m, 1)
        ]));

        await _applier.ApplyAsync(CreateEvent(version: 31, lines: [], deleted: true));

        Assert.Empty(await _dbContext.Entries.ToListAsync());
        var state = Assert.Single(await _dbContext.ProjectionStates.ToListAsync());
        Assert.Equal(31, state.LastVersion);
    }

    [Fact]
    public async Task ApplyAsync_StoresIndirectIncomeExpenseKind()
    {
        await _applier.ApplyAsync(CreateEvent(version: 40, lines:
        [
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 900m, 2)
        ]));

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(2, entry.IncomeExpenseKindId);
    }

    [Fact]
    public async Task ApplyAsync_RejectsUnknownIncomeExpenseKind()
    {
        var exception = await Assert.ThrowsAsync<InvalidDataException>(
            () => _applier.ApplyAsync(CreateEvent(version: 41, lines:
            [
                new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 900m, 99)
            ])));

        Assert.Contains("income/expense kind", exception.Message);
        Assert.Empty(await _dbContext.Entries.ToListAsync());
        Assert.Empty(await _dbContext.ProjectionStates.ToListAsync());
    }

    [Fact]
    public async Task ApplyAsync_StoresNegativeIndirectExpenseReversal()
    {
        await _applier.ApplyAsync(CreateEvent(version: 42, lines:
        [
            new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, -1250m, 2)
        ]));

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(-1250m, entry.Amount);
        Assert.Equal(2, entry.TypeId);
        Assert.Equal(2, entry.IncomeExpenseKindId);
    }

    [Fact]
    public async Task ApplyAsync_StoresSourceSubdivision()
    {
        await _applier.ApplyAsync(CreateEvent(version: 43, lines:
        [
            new RegisterDocumentLine(
                11,
                "ССХ",
                5,
                "Аренда",
                2,
                400m,
                2,
                10,
                "Гинекология")
        ]));

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(11, entry.SubdivisionId);
        Assert.Equal("ССХ", entry.SubdivisionName);
        Assert.Equal(10, entry.SourceSubdivisionId);
        Assert.Equal("Гинекология", entry.SourceSubdivisionName);
    }

    [Fact]
    public async Task ApplyAsync_TreatsLegacyEventWithoutKindAsOwn()
    {
        const string payload = """
            {
              "eventId": "c8f91953-6b56-439f-bcd0-a171b89c8e92",
              "documentType": "IncomeExpensesInput",
              "documentId": 54043195528445953,
              "documentNumber": "ВД000001",
              "version": 50,
              "deleted": false,
              "operationDate": "2026-01-15",
              "lines": [
                {
                  "subdivisionId": 10,
                  "subdivisionName": "Гинекология",
                  "articleId": 5,
                  "articleName": "Аренда",
                  "typeId": 2,
                  "amount": 900
                }
              ],
              "occurredAtUtc": "2026-01-15T12:00:00Z"
            }
            """;
        var integrationEvent = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        await _applier.ApplyAsync(integrationEvent);

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal((int)IncomeExpenseKind.Own, entry.IncomeExpenseKindId);
        Assert.Equal(10, entry.SourceSubdivisionId);
        Assert.Equal("Гинекология", entry.SourceSubdivisionName);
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
