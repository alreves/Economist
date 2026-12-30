using System.Text.Json;
using Economist.Documents;
using Economist.Messaging;
using FixedExpenses.Api.Articles;
using FixedExpenses.Api.Models;
using FixedExpenses.Api.Organization;
using FixedExpenses.Api.Services;
using FixedExpenses.DataAccess;
using FixedExpenses.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace FixedExpenses.Api.Tests;

public class ConditionallyFixedExpenseDocumentServiceTests : IDisposable
{
    private readonly FixedExpensesDbContext _dbContext;
    private readonly FakeOrganizationDirectoryClient _organization;
    private readonly ConditionallyFixedExpenseDocumentService _service;

    public ConditionallyFixedExpenseDocumentServiceTests()
    {
        var options = new DbContextOptionsBuilder<FixedExpensesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new FixedExpensesDbContext(options);
        _organization = new FakeOrganizationDirectoryClient();
        _organization.AddSubdivision(10, "Гинекология");
        _organization.AddSubdivision(11, "ССХ");
        _organization.AddSubdivision(12, "Педиатрия");
        _organization.AddCharacteristic(5, "Площадь", "м²");
        _organization.SetValue(10, 5, new DateOnly(2026, 1, 1), 50m);
        _organization.SetValue(11, 5, new DateOnly(2026, 1, 1), 30m);
        _organization.SetValue(12, 5, new DateOnly(2026, 1, 1), 20m);
        _service = new ConditionallyFixedExpenseDocumentService(
            _dbContext,
            new DocumentIdService(_dbContext),
            new DocumentNumberService(_dbContext),
            _organization,
            new FakeArticleClient());
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAsync_DistributesAndWritesOutboxEvent()
    {
        var created = await _service.CreateAsync(CreateRequest(1000m), createdBy: "Анна Смирнова");

        Assert.StartsWith("УП", created.DocumentNumber);
        Assert.Equal(500m, created.Allocations.Single(x => x.SubdivisionId == 10).Amount);
        Assert.Equal(300m, created.Allocations.Single(x => x.SubdivisionId == 11).Amount);
        Assert.Equal(200m, created.Allocations.Single(x => x.SubdivisionId == 12).Amount);
        Assert.Equal("Анна Смирнова", created.CreatedBy);
        var outbox = Assert.Single(await _dbContext.OutboxMessages.ToListAsync());
        var integrationEvent = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            outbox.Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(created.Id, integrationEvent.DocumentId);
        Assert.Equal(3, integrationEvent.Lines.Count);
        Assert.Equal(1000m, integrationEvent.Lines.Sum(x => x.Amount));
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
    public async Task ListAndDetailsUseIndependentDtos()
    {
        var created = await _service.CreateAsync(CreateRequest(1000m));

        var listItem = Assert.Single(await _service.GetByMonthAsync(2026, 1));
        var details = await _service.GetByIdAsync(created.Id);

        Assert.Equal(created.Id, listItem.Id);
        Assert.Equal(3, listItem.SubdivisionCount);
        Assert.Equal(["Гинекология", "Педиатрия", "ССХ"], listItem.SubdivisionNames.OrderBy(x => x));
        Assert.NotNull(details);
        Assert.Equal(3, details!.Allocations.Count);
        Assert.DoesNotContain(
            typeof(ConditionallyFixedExpenseDocumentListItemDto).GetProperties(),
            property => property.Name == "Allocations");
        Assert.NotEqual(
            typeof(ConditionallyFixedExpenseDocumentListItemDto),
            typeof(ConditionallyFixedExpenseDocumentDetailsDto));
    }

    [Fact]
    public async Task UpdateAndDeleteAsync_PublishReplacementAndDeletionEvents()
    {
        var created = await _service.CreateAsync(CreateRequest(1000m));
        var updated = await _service.UpdateAsync(
            created.Id,
            CreateRequest(2000m),
            updatedBy: "Борис Иванов");

        Assert.NotNull(updated);
        Assert.Equal(1000m, updated!.Allocations.Single(x => x.SubdivisionId == 10).Amount);
        Assert.Equal("Борис Иванов", updated.UpdatedBy);
        Assert.Equal(2, await _dbContext.OutboxMessages.CountAsync());

        Assert.True(await _service.DeleteAsync(created.Id));
        Assert.Empty(await _dbContext.ConditionallyFixedExpenseDocuments.ToListAsync());
        var events = (await _dbContext.OutboxMessages.OrderBy(x => x.OccurredAt).ToListAsync())
            .Select(x => JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
                x.Payload,
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
            .ToList();
        Assert.Equal(3, events.Count);
        Assert.Equal(2000m, events[1].Lines.Sum(x => x.Amount));
        Assert.True(events[2].Deleted);
        Assert.Empty(events[2].Lines);
    }

    [Fact]
    public async Task Workspace_ReturnsReadyListAndEditForm()
    {
        var created = await _service.CreateAsync(CreateRequest(1000m), createdBy: "Анна Смирнова");
        var workspaceService = new ConditionallyFixedExpenseWorkspaceService(
            _service,
            _organization,
            new FakeArticleClient());

        var workspace = await workspaceService.GetByMonthAsync(2026, 1);
        var form = await workspaceService.GetFormAsync(created.Id, null);

        Assert.Equal(created.Id, Assert.Single(workspace.Documents).Id);
        Assert.NotNull(form);
        Assert.Equal(created.Id, form!.Id);
        Assert.Equal("Анна Смирнова", form.CreatedBy);
        Assert.Equal(5, Assert.Single(form.Articles).Id);
        Assert.Equal(5, Assert.Single(form.Characteristics).Id);
        Assert.Equal(3, form.Subdivisions.Count);
        Assert.Equal(3, form.Lines.Count);
    }

    [Fact]
    public async Task GetByMonthAsync_SortsByNumberAndDateAndRejectsSubdivision()
    {
        var first = await _service.CreateAsync(new SaveConditionallyFixedExpenseDocumentRequest
        {
            OperationDate = new DateOnly(2026, 1, 10),
            ArticleId = 5,
            CharacteristicId = 5,
            TotalAmount = 100m,
            SubdivisionIds = [10]
        });
        var second = await _service.CreateAsync(new SaveConditionallyFixedExpenseDocumentRequest
        {
            OperationDate = new DateOnly(2026, 1, 5),
            ArticleId = 5,
            CharacteristicId = 5,
            TotalAmount = 100m,
            SubdivisionIds = [11]
        });

        var byNumber = await _service.GetByMonthAsync(
            2026,
            1,
            DocumentListSortField.Number,
            DocumentSortDirection.Ascending);
        var byDate = await _service.GetByMonthAsync(
            2026,
            1,
            DocumentListSortField.Date,
            DocumentSortDirection.Ascending);
        Assert.Equal([first.Id, second.Id], byNumber.Select(x => x.Id));
        Assert.Equal([second.Id, first.Id], byDate.Select(x => x.Id));
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetByMonthAsync(
            2026,
            1,
            DocumentListSortField.Subdivision,
            DocumentSortDirection.Ascending));
    }

    private static SaveConditionallyFixedExpenseDocumentRequest CreateRequest(decimal amount) => new()
    {
        OperationDate = new DateOnly(2026, 1, 15),
        ArticleId = 5,
        CharacteristicId = 5,
        TotalAmount = amount,
        SubdivisionIds = [10, 11, 12]
    };

    private sealed class FakeOrganizationDirectoryClient : IOrganizationDirectoryClient
    {
        private readonly Dictionary<int, OrganizationSubdivision> _subdivisions = [];
        private readonly Dictionary<int, OrganizationCharacteristic> _characteristics = [];
        private readonly List<(int SubdivisionId, int CharacteristicId, DateOnly Date, decimal Value)> _values = [];

        public void AddSubdivision(int id, string name) =>
            _subdivisions[id] = new OrganizationSubdivision(id, name, false);

        public void AddCharacteristic(int id, string name, string? unit) =>
            _characteristics[id] = new OrganizationCharacteristic(id, name, unit);

        public void SetValue(int subdivisionId, int characteristicId, DateOnly date, decimal value) =>
            _values.Add((subdivisionId, characteristicId, date, value));

        public Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrganizationSubdivision>>(
                _subdivisions.Values.OrderBy(x => x.Name).ToList());

        public Task<OrganizationSubdivision?> GetSubdivisionAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_subdivisions.GetValueOrDefault(id));

        public Task<IReadOnlyDictionary<int, OrganizationSubdivision>> GetSubdivisionsAsync(
            IReadOnlyCollection<int> ids,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<int, OrganizationSubdivision>>(
                _subdivisions.Where(x => ids.Contains(x.Key)).ToDictionary(x => x.Key, x => x.Value));

        public Task<OrganizationCharacteristic?> GetCharacteristicAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_characteristics.GetValueOrDefault(id));

        public Task<IReadOnlyList<OrganizationCharacteristic>> GetCharacteristicsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrganizationCharacteristic>>(
                _characteristics.Values.OrderBy(x => x.Name).ToList());

        public Task<IReadOnlyDictionary<int, decimal>> GetCharacteristicValuesAsync(
            IReadOnlyCollection<int> subdivisionIds,
            int characteristicId,
            DateOnly asOfDate,
            CancellationToken cancellationToken = default)
        {
            var values = _values
                .Where(x => subdivisionIds.Contains(x.SubdivisionId)
                    && x.CharacteristicId == characteristicId
                    && x.Date <= asOfDate)
                .GroupBy(x => x.SubdivisionId)
                .ToDictionary(x => x.Key, x => x.OrderByDescending(v => v.Date).First().Value);
            return Task.FromResult<IReadOnlyDictionary<int, decimal>>(values);
        }
    }

    private sealed class FakeArticleClient : IIncomeExpensesArticleClient
    {
        public Task<IReadOnlyList<ArticleInfo>> GetAllAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ArticleInfo>>(
                [new ArticleInfo(5, "Аренда", false, 2)]);

        public Task<ArticleInfo?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<ArticleInfo?>(
                id == 5 ? new ArticleInfo(5, "Аренда", false, 2) : null);
    }
}
