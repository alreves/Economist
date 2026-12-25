using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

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
    public async Task CreateAsync_CreatesTypedDocumentLinesAndRegisterEntries()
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

        var registerEntries = await _dbContext.IncomeExpensesRegisterEntries
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync();
        Assert.Equal(2, registerEntries.Count);
        Assert.All(registerEntries, x => Assert.Equal(IncomeExpensesTypes.Income, x.TypeId));
    }

    [Fact]
    public async Task CreateAsync_IncomeAndExpenseDocumentsShareOneRegister()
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
        var register = await _dbContext.IncomeExpensesRegisterEntries
            .AsNoTracking()
            .OrderBy(x => x.TypeId)
            .ToListAsync();

        Assert.Equal(
            [IncomeExpensesTypes.Income, IncomeExpensesTypes.Expenses],
            inputs.Select(x => x.TypeId));
        Assert.Equal(
            [
                IncomeExpensesTypes.Income,
                IncomeExpensesTypes.Income,
                IncomeExpensesTypes.Expenses,
                IncomeExpensesTypes.Expenses
            ],
            register.Select(x => x.TypeId));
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
        var keptRegisterId = await _dbContext.IncomeExpensesRegisterEntries
            .Where(x => x.InputLineId == keptLineId)
            .Select(x => x.Id)
            .SingleAsync();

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

        var entries = await _dbContext.IncomeExpensesRegisterEntries
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync();
        Assert.Equal(2, entries.Count);
        var keptEntry = Assert.Single(entries, x => x.InputLineId == keptLineId);
        Assert.Equal(keptRegisterId, keptEntry.Id);
        Assert.Equal(IncomeExpensesTypes.Income, keptEntry.TypeId);
        Assert.Equal(400m, keptEntry.Amount);
        Assert.Equal(new DateOnly(2026, 12, 15), keptEntry.OperationDate);
        Assert.DoesNotContain(entries, x => x.InputLineId == removedLineId);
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
        Assert.Empty(await _dbContext.IncomeExpensesRegisterEntries.ToListAsync());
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
