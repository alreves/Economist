using System.Text.Json;
using Economist.Articles;
using Economist.Documents;
using Economist.Messaging;
using Economist.Organization;
using IncomeExpenses.Api.Models;
using IncomeExpenses.Api.Services;
using IncomeExpenses.DataAccess;
using IncomeExpenses.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace IncomeExpenses.Api.Tests;

public class IncomeExpensesInputServiceTests : IDisposable
{
    private readonly IncomeExpensesDbContext _dbContext;
    private readonly FakeOrganizationDirectoryClient _organization = new();
    private readonly FakeArticleClient _articles = new();
    private readonly IncomeExpensesInputService _service;

    public IncomeExpensesInputServiceTests()
    {
        var options = new DbContextOptionsBuilder<IncomeExpensesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new IncomeExpensesDbContext(options);
        _service = new IncomeExpensesInputService(
            _dbContext,
            new DocumentIdService(_dbContext),
            new DocumentNumberService(_dbContext),
            _organization,
            _articles);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAsync_CreatesTypedDocumentLinesAndOutboxEvent()
    {
        var subdivision = _organization.Add("Терапия");
        var incomeArticle = _articles.Add("Оплата услуг", 1);

        var created = await _service.CreateAsync(
            CreateInput(
                subdivision.Id,
                incomeArticle.Id,
                IncomeExpensesTypes.Income,
                new DateOnly(2026, 12, 23)),
            createdBy: "Анна Смирнова");

        Assert.Equal(IncomeExpensesTypes.Income, created.TypeId);
        Assert.StartsWith("ВД", created.DocumentNumber);
        Assert.Equal(2, created.Lines.Count);
        Assert.Equal(300m, created.Total);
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
        Assert.All(
            integrationEvent.Lines,
            x => Assert.Equal((int)IncomeExpenseKind.Own, x.IncomeExpenseKindId));
        Assert.All(integrationEvent.Lines, x =>
        {
            Assert.Equal(x.SubdivisionId, x.SourceSubdivisionId);
            Assert.Equal(x.SubdivisionName, x.SourceSubdivisionName);
        });
    }

    [Fact]
    public async Task CreateAsync_IncomeAndExpenseDocumentsPublishOneEventStream()
    {
        var subdivision = _organization.Add("Хирургия");
        var incomeArticle = _articles.Add("Операции", 1);
        var expenseArticle = _articles.Add("Материалы", 2);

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

        var inputs = await _dbContext.IncomeExpensesInputs.AsNoTracking()
            .OrderBy(x => x.TypeId)
            .ToListAsync();
        var outbox = await _dbContext.OutboxMessages.AsNoTracking().ToListAsync();

        Assert.StartsWith("ВД", inputs.Single(x => x.TypeId == IncomeExpensesTypes.Income).DocumentNumber);
        Assert.StartsWith("ВР", inputs.Single(x => x.TypeId == IncomeExpensesTypes.Expenses).DocumentNumber);
        Assert.Equal(2, outbox.Count);
        var events = outbox.Select(x => JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            x.Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!).ToList();
        Assert.Contains(events, x => x.Lines.All(line => line.TypeId == 1));
        Assert.Contains(events, x => x.Lines.All(line => line.TypeId == 2));
    }

    [Fact]
    public async Task UpdateAsync_KeepsExistingLineIdentityAndPublishesReplacement()
    {
        var subdivision = _organization.Add("Хирургия");
        var article = _articles.Add("Операции", 1);
        var created = await _service.CreateAsync(
            CreateInput(
                subdivision.Id,
                article.Id,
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
                        ArticleId = article.Id,
                        Amount = 400m
                    },
                    new SaveIncomeExpensesInputLineDto
                    {
                        ArticleId = article.Id,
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
        var outbox = await _dbContext.OutboxMessages.AsNoTracking().ToListAsync();
        Assert.Equal(2, outbox.Count);
        var latest = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            outbox.OrderByDescending(x => x.OccurredAt).First().Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(1300m, latest.Lines.Sum(x => x.Amount));
    }

    [Fact]
    public async Task UpdateAsync_Throws_WhenDocumentTypeChanges()
    {
        var subdivision = _organization.Add("Поликлиника");
        var article = _articles.Add("Оплата", 1);
        var created = await _service.CreateAsync(CreateInput(
            subdivision.Id,
            article.Id,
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
                        ArticleId = article.Id,
                        Amount = 100m
                    }
                ]
            }));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenArticleDoesNotMatchDocumentType()
    {
        var subdivision = _organization.Add("Стационар");
        var expenseArticle = _articles.Add("Питание", 2);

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
    public async Task DeleteAsync_RemovesLinesAndPublishesTombstone()
    {
        var subdivision = _organization.Add("Лаборатория");
        var article = _articles.Add("Анализы", 1);
        var created = await _service.CreateAsync(CreateInput(
            subdivision.Id,
            article.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 1)));

        Assert.True(await _service.DeleteAsync(created.Id));
        Assert.Empty(await _dbContext.IncomeExpensesInputs.ToListAsync());
        Assert.Empty(await _dbContext.IncomeExpensesInputLines.ToListAsync());
        var outbox = await _dbContext.OutboxMessages.AsNoTracking()
            .OrderBy(x => x.OccurredAt)
            .ToListAsync();
        var deletion = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            outbox[^1].Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.True(deletion.Deleted);
    }

    [Fact]
    public async Task GetByMonthAsync_FiltersByPeriodSubdivisionAndType()
    {
        var subdivision = _organization.Add("Терапия");
        var incomeArticle = _articles.Add("Оплата", 1);
        var expenseArticle = _articles.Add("Медикаменты", 2);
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
        Assert.Equal(IncomeExpensesTypes.Income, Assert.Single(incomeOnly).TypeId);
    }

    [Fact]
    public async Task Workspace_ReturnsReadyListAndFormWithExternalDirectories()
    {
        var subdivision = _organization.Add("Терапия");
        var incomeArticle = _articles.Add("Оплата услуг", 1);
        _articles.Add("Расходник", 2);
        var created = await _service.CreateAsync(
            CreateInput(
                subdivision.Id,
                incomeArticle.Id,
                IncomeExpensesTypes.Income,
                new DateOnly(2026, 12, 10)),
            createdBy: "Анна Смирнова");
        var workspaceService = new IncomeExpensesWorkspaceService(
            _service,
            _organization,
            _articles);

        var workspace = await workspaceService.GetByMonthAsync(2026, 12, null);
        var form = await workspaceService.GetFormAsync(created.Id, null, null);

        Assert.Equal(created.Id, Assert.Single(workspace.Inputs).Id);
        Assert.Equal(subdivision.Id, Assert.Single(workspace.Subdivisions).Id);
        Assert.NotNull(form);
        Assert.Equal("Анна Смирнова", form!.CreatedBy);
        Assert.Equal(incomeArticle.Id, Assert.Single(form.Articles).Id);
        Assert.Equal(subdivision.Id, Assert.Single(form.Subdivisions).Id);
    }

    [Fact]
    public async Task GetListByMonthAsync_SortsByNumberDateAndSubdivision()
    {
        var firstSubdivision = _organization.Add("Яблоко");
        var secondSubdivision = _organization.Add("Абрикос");
        var article = _articles.Add("Оплата", 1);
        var first = await _service.CreateAsync(CreateInput(
            firstSubdivision.Id,
            article.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 10)));
        var second = await _service.CreateAsync(CreateInput(
            secondSubdivision.Id,
            article.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 5)));

        var byNumber = await _service.GetListByMonthAsync(
            2026,
            12,
            sortBy: DocumentListSortField.Number,
            sortDirection: DocumentSortDirection.Ascending);
        var byDate = await _service.GetListByMonthAsync(
            2026,
            12,
            sortBy: DocumentListSortField.Date,
            sortDirection: DocumentSortDirection.Ascending);
        var bySubdivision = await _service.GetListByMonthAsync(
            2026,
            12,
            sortBy: DocumentListSortField.Subdivision,
            sortDirection: DocumentSortDirection.Ascending);

        Assert.Equal([first.Id, second.Id], byNumber.Select(x => x.Id));
        Assert.Equal([second.Id, first.Id], byDate.Select(x => x.Id));
        Assert.Equal([second.Id, first.Id], bySubdivision.Select(x => x.Id));
    }

    [Fact]
    public async Task GetListByMonthPageAsync_ReturnsStableServerPage()
    {
        var subdivision = _organization.Add("Терапия");
        var article = _articles.Add("Оплата", 1);
        await _service.CreateAsync(CreateInput(
            subdivision.Id,
            article.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 10)));
        await _service.CreateAsync(CreateInput(
            subdivision.Id,
            article.Id,
            IncomeExpensesTypes.Income,
            new DateOnly(2026, 12, 5)));

        var firstPage = await _service.GetListByMonthPageAsync(
            2026,
            12,
            sortBy: DocumentListSortField.Date,
            sortDirection: DocumentSortDirection.Descending,
            page: 1,
            pageSize: 1);
        var secondPage = await _service.GetListByMonthPageAsync(
            2026,
            12,
            sortBy: DocumentListSortField.Date,
            sortDirection: DocumentSortDirection.Descending,
            page: 2,
            pageSize: 1);

        Assert.Single(firstPage.Items);
        Assert.Single(secondPage.Items);
        Assert.NotEqual(firstPage.Items[0].Id, secondPage.Items[0].Id);
        Assert.Equal(2, firstPage.Pagination.TotalCount);
        Assert.True(firstPage.Pagination.HasNextPage);
        Assert.False(secondPage.Pagination.HasNextPage);
    }

    private static SaveIncomeExpensesInputDto CreateInput(
        int subdivisionId,
        int articleId,
        IncomeExpensesTypes typeId,
        DateOnly operationDate) => new()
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

    private sealed class FakeOrganizationDirectoryClient : IOrganizationDirectoryClient
    {
        private readonly Dictionary<int, OrganizationSubdivision> _items = [];

        public OrganizationSubdivision Add(string name)
        {
            var item = new OrganizationSubdivision(_items.Count + 1, name, false);
            _items[item.Id] = item;
            return item;
        }

        public Task<OrganizationSubdivision?> GetSubdivisionAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrganizationSubdivision>>(
                _items.Values.OrderBy(x => x.Name).ToList());
    }

    private sealed class FakeArticleClient : IArticlesDirectoryClient
    {
        private readonly Dictionary<int, ArticleInfo> _items = [];

        public ArticleInfo Add(string name, int typeId)
        {
            var item = new ArticleInfo(_items.Count + 1, name, false, typeId);
            _items[item.Id] = item;
            return item;
        }

        public Task<IReadOnlyList<ArticleInfo>> GetAllAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ArticleInfo>>(_items.Values.ToList());
    }
}
