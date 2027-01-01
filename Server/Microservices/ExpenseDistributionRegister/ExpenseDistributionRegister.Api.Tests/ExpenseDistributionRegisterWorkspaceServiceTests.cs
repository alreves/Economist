using Economist.Messaging;
using Economist.Documents;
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
                "SubdivisionServiceProvisionDocument",
                100,
                "ОУ000001",
                1,
                false,
                new DateOnly(2026, 12, 1),
                10,
                "Хирургия",
                [new ExpenseDistributionRegisterRecipient(11, "Терапия")],
                DateTime.UtcNow));
        await new ExpenseDistributionRegisterProjectionApplier(_dbContext).ApplyAsync(
            new ExpenseDistributionRegisterChangedEvent(
                Guid.NewGuid(),
                "ActualServiceQuantityDocument",
                101,
                "КУ000001",
                1,
                false,
                new DateOnly(2026, 12, 1),
                11,
                "Терапия",
                [new ExpenseDistributionRegisterRecipient(12, "Лаборатория")],
                DateTime.UtcNow));
        await new ExpenseDistributionRegisterProjectionApplier(_dbContext).ApplyAsync(
            new ExpenseDistributionRegisterChangedEvent(
                Guid.NewGuid(),
                "SubdivisionServiceProvisionDocument",
                102,
                "ОУ000002",
                1,
                false,
                new DateOnly(2026, 12, 1),
                13,
                "Диагностика",
                [new ExpenseDistributionRegisterRecipient(12, "Лаборатория")],
                DateTime.UtcNow));
        await new ExpenseDistributionRegisterProjectionApplier(_dbContext).ApplyAsync(
            new ExpenseDistributionRegisterChangedEvent(
                Guid.NewGuid(),
                "ActualServiceQuantityDocument",
                103,
                "КУ000003",
                1,
                false,
                new DateOnly(2026, 12, 1),
                10,
                "Хирургия",
                [new ExpenseDistributionRegisterRecipient(11, "Терапия")],
                DateTime.UtcNow));
        var service = new ExpenseDistributionRegisterWorkspaceService(_dbContext);

        var workspace = await service.GetByMonthAsync(2026, 12);

        Assert.Equal(3, workspace.Entries.Count);
        var first = Assert.Single(
            workspace.Entries,
            x => x.SourceSubdivisionId == 10);
        Assert.Equal(new DateOnly(2026, 12, 1), first.PeriodMonth);
        Assert.Equal("Терапия", first.RecipientSubdivisionName);
        Assert.Equal(2, first.Level);
        Assert.Collection(
            first.SourceDocuments,
            document =>
            {
                Assert.Equal("КУ000003", document.SourceDocumentNumber);
                Assert.Equal(
                    "ActualServiceQuantityDocument",
                    document.SourceDocumentType);
                Assert.Equal(
                    "Фактическое количество оказанных услуг",
                    document.SourceDocumentTypeName);
            },
            document =>
            {
                Assert.Equal("ОУ000001", document.SourceDocumentNumber);
                Assert.Equal(
                    "SubdivisionServiceProvisionDocument",
                    document.SourceDocumentType);
                Assert.Equal(
                    "Оказание услуг подразделениям",
                    document.SourceDocumentTypeName);
            });
        Assert.All(
            workspace.Entries.Where(x => x.RecipientSubdivisionId == 12),
            x => Assert.Equal(3, x.Level));
        var bySource = await service.GetByMonthAsync(
            2026,
            12,
            RegisterListSortField.SourceSubdivision,
            DocumentSortDirection.Ascending);
        Assert.Equal(
            [13, 11, 10],
            bySource.Entries.Select(x => x.SourceSubdivisionId));
        var byRecipient = await service.GetByMonthAsync(
            2026,
            12,
            RegisterListSortField.RecipientSubdivision,
            DocumentSortDirection.Ascending);
        Assert.Equal(
            ["Лаборатория", "Лаборатория", "Терапия"],
            byRecipient.Entries.Select(x => x.RecipientSubdivisionName));
        Assert.Empty((await service.GetByMonthAsync(2027, 1)).Entries);
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetByMonthAsync(2026, 13));
    }
}
