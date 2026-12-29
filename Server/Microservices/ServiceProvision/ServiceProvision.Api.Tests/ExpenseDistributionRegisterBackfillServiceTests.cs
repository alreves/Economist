using Microsoft.EntityFrameworkCore;
using ServiceProvision.Api.Register;
using ServiceProvision.DataAccess;
using ServiceProvision.DataAccess.Entities;

namespace ServiceProvision.Api.Tests;

public class ExpenseDistributionRegisterBackfillServiceTests : IDisposable
{
    private readonly ServiceProvisionDbContext _dbContext;

    public ExpenseDistributionRegisterBackfillServiceTests()
    {
        var options = new DbContextOptionsBuilder<ServiceProvisionDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ServiceProvisionDbContext(options);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task BackfillAsync_CreatesMissingMessageOnlyOnce()
    {
        var now = DateTime.UtcNow;
        var document = new SubdivisionServiceProvisionDocument
        {
            Id = 36028797018963969,
            ExecutorSubdivisionId = 10,
            ExecutorSubdivisionName = "Хирургия",
            DistributionMethodId = 1,
            PeriodMonth = new DateOnly(2026, 12, 1),
            DocumentNumber = "ОУ000001",
            DocumentNumberYear = 2026,
            CreatedAt = now
        };
        document.Recipients.Add(new SubdivisionServiceProvisionRecipient
        {
            SubdivisionId = 11,
            SubdivisionName = "Терапия"
        });
        _dbContext.SubdivisionServiceProvisionDocuments.Add(document);
        await _dbContext.SaveChangesAsync();
        var backfill = new ExpenseDistributionRegisterBackfillService(_dbContext);

        var firstRun = await backfill.BackfillAsync();
        var secondRun = await backfill.BackfillAsync();

        Assert.Equal(1, firstRun);
        Assert.Equal(0, secondRun);
        Assert.Equal(
            "expense-distribution:service-provision:36028797018963969",
            Assert.Single(await _dbContext.OutboxMessages.ToListAsync()).MessageKey);
    }
}
