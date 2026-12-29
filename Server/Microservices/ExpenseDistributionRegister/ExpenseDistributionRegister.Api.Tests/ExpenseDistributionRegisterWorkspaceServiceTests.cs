using Economist.Messaging;
using ExpenseDistributionRegister.Api.Services;
using ExpenseDistributionRegister.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDistributionRegister.Api.Tests;

public class ExpenseDistributionRegisterWorkspaceServiceTests : IDisposable
{
    private readonly ExpenseDistributionRegisterDbContext _dbContext;

    public ExpenseDistributionRegisterWorkspaceServiceTests()
    {
        var options = new DbContextOptionsBuilder<ExpenseDistributionRegisterDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ExpenseDistributionRegisterDbContext(options);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task GetByMonthAsync_ReturnsSourceRecipientPairs()
    {
        await new ExpenseDistributionRegisterProjectionApplier(_dbContext).ApplyAsync(
            new ExpenseDistributionRegisterChangedEvent(
                Guid.NewGuid(),
                "ServiceProvision",
                100,
                "ОУ000001",
                1,
                false,
                new DateOnly(2026, 12, 1),
                10,
                "Хирургия",
                [new ExpenseDistributionRegisterRecipient(11, "Терапия")],
                DateTime.UtcNow));
        var service = new ExpenseDistributionRegisterWorkspaceService(_dbContext);

        var workspace = await service.GetByMonthAsync(2026, 12);

        var entry = Assert.Single(workspace.Entries);
        Assert.Equal("Хирургия", entry.SourceSubdivisionName);
        Assert.Equal("Терапия", entry.RecipientSubdivisionName);
        Assert.Empty((await service.GetByMonthAsync(2027, 1)).Entries);
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetByMonthAsync(2026, 13));
    }
}
