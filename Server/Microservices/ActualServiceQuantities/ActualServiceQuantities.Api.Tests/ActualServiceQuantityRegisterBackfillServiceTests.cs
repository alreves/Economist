using ActualServiceQuantities.Api.Register;
using ActualServiceQuantities.DataAccess;
using ActualServiceQuantities.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantities.Api.Tests;

public class ActualServiceQuantityRegisterBackfillServiceTests : IDisposable
{
    private readonly ActualServiceQuantitiesDbContext _dbContext;

    public ActualServiceQuantityRegisterBackfillServiceTests()
    {
        var options = new DbContextOptionsBuilder<ActualServiceQuantitiesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ActualServiceQuantitiesDbContext(options);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task BackfillAsync_CreatesMissingMessagesOnlyOnce()
    {
        var now = DateTime.UtcNow;
        var service = new ProvidedService
        {
            Id = 2,
            Name = "Анализ крови",
            CreatedAt = now
        };
        var document = new ActualServiceQuantityDocument
        {
            Id = 576460752303423489,
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = 10,
            SourceSubdivisionName = "Хирургия",
            ProvidedServiceId = service.Id,
            ProvidedService = service,
            ProvidedServiceName = service.Name,
            DocumentNumber = "КУ000001",
            DocumentNumberYear = 2026,
            CreatedAt = now
        };
        document.Lines.Add(new ActualServiceQuantityLine
        {
            RecipientSubdivisionId = 11,
            RecipientSubdivisionName = "Терапия",
            Quantity = 1.25m
        });
        _dbContext.ProvidedServices.Add(service);
        _dbContext.ActualServiceQuantityDocuments.Add(document);
        await _dbContext.SaveChangesAsync();
        var backfill = new ActualServiceQuantityRegisterBackfillService(_dbContext);

        var firstRun = await backfill.BackfillAsync();
        var secondRun = await backfill.BackfillAsync();

        Assert.Equal(2, firstRun);
        Assert.Equal(0, secondRun);
        var outbox = await _dbContext.OutboxMessages.ToListAsync();
        Assert.Equal(2, outbox.Count);
        Assert.Contains(
            outbox,
            x => x.Topic == Economist.Messaging.MessagingTopics.ActualServiceQuantitiesRegister);
        Assert.Contains(
            outbox,
            x => x.Topic == Economist.Messaging.MessagingTopics.ExpenseDistributionRegister);
    }
}
