using Economist.Messaging;
using ExpenseDistributionRegister.Api.Services;
using ExpenseDistributionRegister.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDistributionRegister.Api.Tests;

public class ExpenseDistributionRegisterProjectionApplierTests : IDisposable
{
    private readonly ExpenseDistributionRegisterDbContext _dbContext;
    private readonly ExpenseDistributionRegisterProjectionApplier _applier;

    public ExpenseDistributionRegisterProjectionApplierTests()
    {
        var options = new DbContextOptionsBuilder<ExpenseDistributionRegisterDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ExpenseDistributionRegisterDbContext(options);
        _applier = new ExpenseDistributionRegisterProjectionApplier(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task ApplyAsync_MaterializesUniqueSourceRecipientPairs()
    {
        await _applier.ApplyAsync(CreateEvent("ServiceProvision", 100, 1,
        [
            new ExpenseDistributionRegisterRecipient(11, "Терапия"),
            new ExpenseDistributionRegisterRecipient(12, "Хирургия")
        ]));
        await _applier.ApplyAsync(CreateEvent("ActualServiceQuantityDocument", 200, 1,
        [
            new ExpenseDistributionRegisterRecipient(11, "Терапия")
        ]));

        Assert.Equal(2, await _dbContext.Entries.CountAsync());
        Assert.Equal(3, await _dbContext.Contributions.CountAsync());
        Assert.Equal(2, await _dbContext.ProjectionStates.CountAsync());
        var entry = await _dbContext.Entries.SingleAsync(
            x => x.RecipientSubdivisionId == 11);
        Assert.Equal("Хирургия", entry.SourceSubdivisionName);
        Assert.Equal(new DateOnly(2026, 12, 1), entry.PeriodMonth);
    }

    [Fact]
    public async Task ApplyAsync_KeepsPairUntilLastContributingDocumentIsDeleted()
    {
        var serviceProvision = CreateEvent("ServiceProvision", 100, 1,
            [new ExpenseDistributionRegisterRecipient(11, "Терапия")]);
        var actualQuantity = CreateEvent("ActualServiceQuantityDocument", 200, 1,
            [new ExpenseDistributionRegisterRecipient(11, "Терапия")]);
        await _applier.ApplyAsync(serviceProvision);
        await _applier.ApplyAsync(actualQuantity);

        await _applier.ApplyAsync(CreateDeletion("ServiceProvision", 100, 2));

        Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(200UL, Assert.Single(
            await _dbContext.Contributions.ToListAsync()).SourceDocumentId);

        await _applier.ApplyAsync(CreateDeletion("ActualServiceQuantityDocument", 200, 2));

        Assert.Empty(await _dbContext.Entries.ToListAsync());
        Assert.Empty(await _dbContext.Contributions.ToListAsync());
    }

    [Fact]
    public async Task ApplyAsync_ReplacesContributionsOnUpdate()
    {
        await _applier.ApplyAsync(CreateEvent("ServiceProvision", 100, 1,
            [new ExpenseDistributionRegisterRecipient(11, "Терапия")]));
        await _applier.ApplyAsync(CreateEvent("ServiceProvision", 100, 2,
            [new ExpenseDistributionRegisterRecipient(12, "Хирургия")]));

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(12, entry.RecipientSubdivisionId);
        Assert.Single(await _dbContext.Contributions.ToListAsync());
        Assert.Equal(2, Assert.Single(
            await _dbContext.ProjectionStates.ToListAsync()).LastVersion);
    }

    [Fact]
    public async Task ApplyAsync_IgnoresDuplicateAndStaleVersions()
    {
        var current = CreateEvent("ServiceProvision", 100, 5,
            [new ExpenseDistributionRegisterRecipient(11, "Терапия")]);
        await _applier.ApplyAsync(current);
        await _applier.ApplyAsync(CreateEvent("ServiceProvision", 100, 4,
            [new ExpenseDistributionRegisterRecipient(12, "Хирургия")]));

        var entry = Assert.Single(await _dbContext.Entries.ToListAsync());
        Assert.Equal(11, entry.RecipientSubdivisionId);
        Assert.Equal(current.EventId, Assert.Single(
            await _dbContext.ProjectionStates.ToListAsync()).LastEventId);
    }

    [Fact]
    public async Task ApplyAsync_RejectsInvalidEvent()
    {
        var invalid = CreateEvent("ServiceProvision", 100, 1,
        [
            new ExpenseDistributionRegisterRecipient(11, "Терапия"),
            new ExpenseDistributionRegisterRecipient(11, "Терапия")
        ]);

        await Assert.ThrowsAsync<InvalidDataException>(() => _applier.ApplyAsync(invalid));
        Assert.Empty(await _dbContext.Entries.ToListAsync());
    }

    private static ExpenseDistributionRegisterChangedEvent CreateEvent(
        string documentType,
        ulong documentId,
        long version,
        IReadOnlyList<ExpenseDistributionRegisterRecipient> recipients) =>
        new(
            Guid.NewGuid(),
            documentType,
            documentId,
            "ОУ000001",
            version,
            false,
            new DateOnly(2026, 12, 1),
            10,
            "Хирургия",
            recipients,
            DateTime.UtcNow);

    private static ExpenseDistributionRegisterChangedEvent CreateDeletion(
        string documentType,
        ulong documentId,
        long version) =>
        new(
            Guid.NewGuid(),
            documentType,
            documentId,
            "ОУ000001",
            version,
            true,
            new DateOnly(2026, 12, 1),
            10,
            "Хирургия",
            [],
            DateTime.UtcNow);
}
