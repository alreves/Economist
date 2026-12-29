using System.Text.Json;
using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Tests;

public class LegacyRegisterOutboxBackfillServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;

    public LegacyRegisterOutboxBackfillServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new EconomistDbContext(options);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task BackfillAsync_QueuesExistingDocumentsOnce()
    {
        var inputArticle = new IncomeExpensesItem
        {
            Name = "Оплата",
            TypeId = IncomeExpensesTypes.Income,
            CreatedAt = DateTime.UtcNow
        };
        var expenseArticle = new IncomeExpensesItem
        {
            Name = "Аренда",
            TypeId = IncomeExpensesTypes.Expenses,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.IncomeExpensesItems.AddRange(inputArticle, expenseArticle);
        await _dbContext.SaveChangesAsync();

        var createdAt = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
        var input = new IncomeExpensesInput
        {
            Id = 18014398509481992,
            SubdivisionId = 10,
            SubdivisionName = "Гинекология",
            TypeId = IncomeExpensesTypes.Income,
            OperationDate = new DateOnly(2026, 1, 10),
            DocumentNumber = "ВР000001",
            DocumentNumberYear = 2026,
            CreatedAt = createdAt
        };
        input.Lines.Add(new IncomeExpensesInputLine
        {
            ArticleId = inputArticle.Id,
            ArticleName = inputArticle.Name,
            Amount = 750m
        });
        var fixedExpense = new ConditionallyFixedExpenseDocument
        {
            Id = 36028797018963969,
            OperationDate = new DateOnly(2026, 1, 10),
            DocumentNumber = "УП000001",
            DocumentNumberYear = 2026,
            ArticleId = expenseArticle.Id,
            Article = expenseArticle,
            CharacteristicId = 5,
            CharacteristicName = "Площадь",
            TotalAmount = 1000m,
            CreatedAt = createdAt
        };
        fixedExpense.Allocations.Add(new ConditionallyFixedExpenseAllocation
        {
            SubdivisionId = 10,
            SubdivisionName = "Гинекология",
            CharacteristicValue = 60m,
            Amount = 600m
        });
        fixedExpense.Allocations.Add(new ConditionallyFixedExpenseAllocation
        {
            SubdivisionId = 11,
            SubdivisionName = "ССХ",
            CharacteristicValue = 40m,
            Amount = 400m
        });
        _dbContext.IncomeExpensesInputs.Add(input);
        _dbContext.ConditionallyFixedExpenseDocuments.Add(fixedExpense);
        await _dbContext.SaveChangesAsync();

        var service = new LegacyRegisterOutboxBackfillService(_dbContext);

        var firstRun = await service.BackfillAsync();
        var secondRun = await service.BackfillAsync();

        Assert.Equal(2, firstRun);
        Assert.Equal(0, secondRun);
        var messages = await _dbContext.OutboxMessages
            .AsNoTracking()
            .OrderBy(x => x.MessageKey)
            .ToListAsync();
        Assert.Equal(2, messages.Count);
        Assert.All(messages, message => Assert.Equal(MessagingTopics.IncomeExpensesRegister, message.Topic));

        var events = messages
            .Select(message => JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
                message.Payload,
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
            .ToList();
        var inputEvent = Assert.Single(events, x => x.DocumentId == input.Id);
        Assert.Equal(DocumentType.IncomeExpensesInput.ToString(), inputEvent.DocumentType);
        Assert.Equal(createdAt.Ticks, inputEvent.Version);
        Assert.Equal(750m, Assert.Single(inputEvent.Lines).Amount);
        Assert.All(
            inputEvent.Lines,
            line => Assert.Equal((int)IncomeExpenseKind.Own, line.IncomeExpenseKindId));

        var fixedEvent = Assert.Single(events, x => x.DocumentId == fixedExpense.Id);
        Assert.Equal(DocumentType.ConditionallyFixedExpense.ToString(), fixedEvent.DocumentType);
        Assert.Equal(2, fixedEvent.Lines.Count);
        Assert.Equal(1000m, fixedEvent.Lines.Sum(x => x.Amount));
        Assert.All(
            fixedEvent.Lines,
            line => Assert.Equal((int)IncomeExpenseKind.Own, line.IncomeExpenseKindId));
    }
}
