using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Economist.Data.Tests;

public class IncomeExpensesInputServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly IncomeExpensesInputService _service;

    public IncomeExpensesInputServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _service = new IncomeExpensesInputService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAsync_CreatesTypedDocumentLinesAndOutboxEvent()
    {
        var subdivision = AddSubdivision("Терапия");
        var incomeArticle = AddArticle("Оплата услуг", IncomeExpensesTypes.Income);
        await _dbContext.SaveChangesAsync();

        var created = await _service.CreateAsync(
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Income,
                OperationDate = new DateOnly(2026, 12, 23),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = incomeArticle.Id,
                        Amount = 10000m
                    },
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = incomeArticle.Id,
                        Amount = 2500.50m
                    }
                ]
            },
            createdBy: "Анна Смирнова");

        Assert.Equal(IncomeExpensesTypes.Income, created.TypeId);
        Assert.Equal(2, created.Lines.Count);
        Assert.Equal(12500.50m, created.Total);
        Assert.Equal("Анна Смирнова", created.CreatedBy);
        Assert.Null(created.UpdatedBy);

        var outbox = Assert.Single(await _dbContext.OutboxMessages.AsNoTracking().ToListAsync());
        var integrationEvent = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            outbox.Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(integrationEvent);
        Assert.False(integrationEvent!.Deleted);
        Assert.Equal(2, integrationEvent.Lines.Count);
        Assert.All(integrationEvent.Lines, x => Assert.Equal(1, x.TypeId));
        Assert.All(integrationEvent.Lines, x =>
        {
            Assert.Equal(x.SubdivisionId, x.SourceSubdivisionId);
            Assert.Equal(x.SubdivisionName, x.SourceSubdivisionName);
        });
    }

    [Fact]
    public async Task CreateAsync_IncomeAndExpenseDocumentsPublishOneEventStream()
    {
        var subdivision = AddSubdivision("Хирургия");
        var incomeArticle = AddArticle("Операции", IncomeExpensesTypes.Income);
        var expenseArticle = AddArticle("Материалы", IncomeExpensesTypes.Expenses);
        await _dbContext.SaveChangesAsync();

        await _service.CreateAsync(CreateInput(
            subdivision.Id,
            incomeArticle.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 10)));
        await _service.CreateAsync(CreateInput(
            subdivision.Id,
            expenseArticle.Id,
            IncomeExpensesTypes.Expenses,
            new DateOnly(2026, 12, 10)));

        var inputs = await _dbContext.IncomeExpensesInputs
            .AsNoTracking()
            .OrderBy(x => x.TypeId)
            .ToListAsync();
        var outbox = await _dbContext.OutboxMessages
            .AsNoTracking()
            .OrderBy(x => x.OccurredAt)
            .ToListAsync();

        Assert.Equal(
            [IncomeExpensesTypes.Income, IncomeExpensesTypes.Expenses],
            inputs.Select(x => x.TypeId));
        Assert.Equal(2, outbox.Count);
        var events = outbox.Select(x => JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            x.Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!).ToList();
        Assert.Contains(events, x => x.Lines.All(line => line.TypeId == 1));
        Assert.Contains(events, x => x.Lines.All(line => line.TypeId == 2));
    }

    [Fact]
    public async Task UpdateAsync_SynchronizesRegisterAndKeepsExistingLineIdentity()
    {
        var subdivision = AddSubdivision("Хирургия");
        var incomeArticle = AddArticle("Операции", IncomeExpensesTypes.Income);
        await _dbContext.SaveChangesAsync();

        var created = await _service.CreateAsync(
            CreateInput(
                subdivision.Id,
                incomeArticle.Id,
                IncomeExpensesTypes.Income,
                new DateOnly(2026, 12, 10)),
            createdBy: "Анна Смирнова");
        var keptLineId = created.Lines[0].Id;
        var removedLineId = created.Lines[1].Id;

        var updated = await _service.UpdateAsync(
            created.Id,
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Income,
                OperationDate = new DateOnly(2026, 12, 15),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        Id = keptLineId,
                        ArticleId = incomeArticle.Id,
                        Amount = 400m
                    },
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = incomeArticle.Id,
                        Amount = 900m
                    }
                ]
            },
            updatedBy: "Борис Иванов");

        Assert.NotNull(updated);
        Assert.Equal(2, updated!.Lines.Count);
        Assert.DoesNotContain(updated.Lines, x => x.Id == removedLineId);
        Assert.Equal(1300m, updated.Total);
        Assert.Equal("Анна Смирнова", updated.CreatedBy);
        Assert.Equal("Борис Иванов", updated.UpdatedBy);

        var outbox = await _dbContext.OutboxMessages
            .AsNoTracking()
            .OrderBy(x => x.OccurredAt)
            .ToListAsync();
        Assert.Equal(2, outbox.Count);
        var latest = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            outbox[^1].Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(new DateOnly(2026, 12, 15), latest.OperationDate);
        Assert.Equal(1300m, latest.Lines.Sum(x => x.Amount));
    }

    [Fact]
    public async Task UpdateAsync_RemovesPreExistingLegacyRegisterRows()
    {
        var subdivision = AddSubdivision("Терапия");
        var article = AddArticle("Оплата", IncomeExpensesTypes.Income);
        await _dbContext.SaveChangesAsync();
        var created = await _service.CreateAsync(CreateInput(
            subdivision.Id,
            article.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 10)));
        var input = await _dbContext.IncomeExpensesInputs
            .Include(x => x.Lines)
            .SingleAsync(x => x.Id == created.Id);
        var line = input.Lines.First();
        var legacyArticle = await _dbContext.IncomeExpensesItems.SingleAsync(
            x => x.Id == line.ArticleId);
        _dbContext.IncomeExpensesRegisterEntries.Add(new IncomeExpensesRegisterEntry
        {
            DocumentType = DocumentType.IncomeExpensesInput,
            InputLine = line,
            SubdivisionId = input.SubdivisionId,
            SubdivisionName = input.SubdivisionName,
            ArticleId = line.ArticleId,
            Article = legacyArticle,
            TypeId = IncomeExpensesTypes.Income,
            OperationDate = input.OperationDate,
            Amount = line.Amount,
            CreatedAt = DateTime.UtcNow
        });
        await _dbContext.SaveChangesAsync();

        var updated = await _service.UpdateAsync(
            created.Id,
            new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Income,
                OperationDate = new DateOnly(2026, 12, 12),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        Id = line.Id,
                        ArticleId = article.Id,
                        Amount = 300m
                    }
                ]
            });

        Assert.NotNull(updated);
        Assert.Empty(await _dbContext.IncomeExpensesRegisterEntries.ToListAsync());
        Assert.Equal(2, await _dbContext.OutboxMessages.CountAsync());
    }

    [Fact]
    public async Task UpdateAsync_Throws_WhenDocumentTypeChanges()
    {
        var subdivision = AddSubdivision("Поликлиника");
        var incomeArticle = AddArticle("Оплата", IncomeExpensesTypes.Income);
        await _dbContext.SaveChangesAsync();
        var created = await _service.CreateAsync(CreateInput(
            subdivision.Id,
            incomeArticle.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 1)));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateAsync(created.Id, new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Expenses,
                OperationDate = new DateOnly(2026, 12, 1),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        Id = created.Lines[0].Id,
                        ArticleId = incomeArticle.Id,
                        Amount = 100m
                    }
                ]
            }));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenArticleDoesNotMatchDocumentType()
    {
        var subdivision = AddSubdivision("Стационар");
        var expenseArticle = AddArticle("Питание", IncomeExpensesTypes.Expenses);
        await _dbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveIncomeExpensesInputDto
            {
                SubdivisionId = subdivision.Id,
                TypeId = IncomeExpensesTypes.Income,
                OperationDate = new DateOnly(2026, 12, 1),
                Lines =
                [
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = expenseArticle.Id,
                        Amount = 100m
                    }
                ]
            }));
    }

    [Fact]
    public async Task DeleteAsync_RemovesInputLinesAndRegisterEntries()
    {
        var subdivision = AddSubdivision("Лаборатория");
        var article = AddArticle("Анализы", IncomeExpensesTypes.Income);
        await _dbContext.SaveChangesAsync();
        var created = await _service.CreateAsync(CreateInput(
            subdivision.Id,
            article.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 1)));

        var deleted = await _service.DeleteAsync(created.Id);

        Assert.True(deleted);
        Assert.Empty(await _dbContext.IncomeExpensesInputs.ToListAsync());
        Assert.Empty(await _dbContext.IncomeExpensesInputLines.ToListAsync());
        var outbox = await _dbContext.OutboxMessages
            .AsNoTracking()
            .OrderBy(x => x.OccurredAt)
            .ToListAsync();
        var deletion = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            outbox[^1].Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.True(deletion.Deleted);
    }

    [Fact]
    public async Task GetByMonthAsync_FiltersByCalendarMonthSubdivisionAndDocumentType()
    {
        var subdivision = AddSubdivision("Терапия");
        var incomeArticle = AddArticle("Оплата", IncomeExpensesTypes.Income);
        var expenseArticle = AddArticle("Медикаменты", IncomeExpensesTypes.Expenses);
        await _dbContext.SaveChangesAsync();

        await _service.CreateAsync(CreateInput(
            subdivision.Id,
            incomeArticle.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 1)));
        await _service.CreateAsync(CreateInput(
            subdivision.Id,
            expenseArticle.Id,
            IncomeExpensesTypes.Expenses,
            new DateOnly(2026, 12, 2)));

        var all = await _service.GetByMonthAsync(2026, 12, subdivision.Id);
        var incomeOnly = await _service.GetByMonthAsync(
            2026,
            12,
            subdivision.Id,
            IncomeExpensesTypes.Income);

        Assert.Equal(2, all.Count);
        var input = Assert.Single(incomeOnly);
        Assert.Equal(IncomeExpensesTypes.Income, input.TypeId);
    }

    private static SaveIncomeExpensesInputDto CreateInput(
        int subdivisionId,
        int articleId,
        IncomeExpensesTypes typeId,
        DateOnly operationDate)
    {
        return new SaveIncomeExpensesInputDto
        {
            SubdivisionId = subdivisionId,
            TypeId = typeId,
            OperationDate = operationDate,
            Lines =
            [
                new SaveIncomeExpensesInputLineDto
                {
                    ArticleId = articleId,
                    Amount = 100m
                },
                new SaveIncomeExpensesInputLineDto
                {
                    ArticleId = articleId,
                    Amount = 200m
                }
            ]
        };
    }

    private Subdivision AddSubdivision(string name)
    {
        var subdivision = new Subdivision { Name = name, CreatedAt = DateTime.UtcNow };
        _dbContext.Subdivisions.Add(subdivision);
        return subdivision;
    }

    private IncomeExpensesItem AddArticle(string name, IncomeExpensesTypes type)
    {
        var article = new IncomeExpensesItem
        {
            Name = name,
            TypeId = type,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.IncomeExpensesItems.Add(article);
        return article;
    }
}
