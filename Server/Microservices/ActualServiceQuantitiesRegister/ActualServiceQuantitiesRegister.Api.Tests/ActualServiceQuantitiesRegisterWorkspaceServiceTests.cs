using ActualServiceQuantitiesRegister.Api.Services;
using ActualServiceQuantitiesRegister.DataAccess;
using Economist.Documents;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantitiesRegister.Api.Tests;

public class ActualServiceQuantitiesRegisterWorkspaceServiceTests : IDisposable
{
    private readonly ActualServiceQuantitiesRegisterDbContext _dbContext;

    public ActualServiceQuantitiesRegisterWorkspaceServiceTests()
    {
        var options = new DbContextOptionsBuilder<ActualServiceQuantitiesRegisterDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ActualServiceQuantitiesRegisterDbContext(options);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task GetByMonthAsync_ReturnsReadyEntriesForCalendarMonth()
    {
        await new ActualServiceQuantitiesRegisterProjectionApplier(_dbContext).ApplyAsync(
            new ActualServiceQuantityRegisterChangedEvent(
                Guid.NewGuid(),
                576460752303423489,
                "КУ000001",
                1,
                false,
                new DateOnly(2026, 12, 1),
                10,
                "Хирургия",
                4,
                "Перевязка",
                [new ActualServiceQuantityRegisterLine(11, "Терапия", 1.25m)],
                DateTime.UtcNow));
        var service = new ActualServiceQuantitiesRegisterWorkspaceService(_dbContext);

        var workspace = await service.GetByMonthAsync(2026, 12);

        var entry = Assert.Single(workspace.Entries);
        Assert.Equal("КУ000001", entry.SourceDocumentNumber);
        Assert.Equal("Хирургия", entry.SourceSubdivisionName);
        Assert.Equal("Перевязка", entry.ProvidedServiceName);
        Assert.Equal("Терапия", entry.RecipientSubdivisionName);
        Assert.Equal(1.25m, entry.Quantity);
        Assert.Empty((await service.GetByMonthAsync(2027, 1)).Entries);
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetByMonthAsync(2026, 13));
    }

    [Fact]
    public async Task GetByMonthAsync_SortsBySourceAndRecipientSubdivision()
    {
        var applier = new ActualServiceQuantitiesRegisterProjectionApplier(_dbContext);
        await applier.ApplyAsync(new ActualServiceQuantityRegisterChangedEvent(
            Guid.NewGuid(),
            1,
            "КУ000001",
            1,
            false,
            new DateOnly(2026, 12, 1),
            10,
            "Яблоко",
            1,
            "Услуга 1",
            [new ActualServiceQuantityRegisterLine(11, "Виноград", 1m)],
            DateTime.UtcNow));
        await applier.ApplyAsync(new ActualServiceQuantityRegisterChangedEvent(
            Guid.NewGuid(),
            2,
            "КУ000002",
            1,
            false,
            new DateOnly(2026, 12, 1),
            20,
            "Абрикос",
            2,
            "Услуга 2",
            [new ActualServiceQuantityRegisterLine(21, "Береза", 1m)],
            DateTime.UtcNow));
        var service = new ActualServiceQuantitiesRegisterWorkspaceService(_dbContext);

        var bySource = await service.GetByMonthAsync(
            2026,
            12,
            RegisterListSortField.SourceSubdivision,
            DocumentSortDirection.Ascending);
        var byRecipient = await service.GetByMonthAsync(
            2026,
            12,
            RegisterListSortField.RecipientSubdivision,
            DocumentSortDirection.Ascending);

        Assert.Equal(
            ["Абрикос", "Яблоко"],
            bySource.Entries.Select(x => x.SourceSubdivisionName));
        Assert.Equal(
            ["Береза", "Виноград"],
            byRecipient.Entries.Select(x => x.RecipientSubdivisionName));
    }
}
