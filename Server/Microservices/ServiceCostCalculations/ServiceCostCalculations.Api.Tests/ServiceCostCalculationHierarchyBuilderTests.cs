using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Clients;
using ServiceCostCalculations.Api.Services;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Tests;

public class ServiceCostCalculationHierarchyBuilderTests : IDisposable
{
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly FakeRegisterClient _client = new();
    private readonly ServiceCostCalculationHierarchyBuilder _builder;
    private readonly ServiceCostCalculationDocument _document;

    public ServiceCostCalculationHierarchyBuilderTests()
    {
        var options = new DbContextOptionsBuilder<ServiceCostCalculationsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ServiceCostCalculationsDbContext(options);
        _builder = new ServiceCostCalculationHierarchyBuilder(_dbContext, _client);
        _document = new ServiceCostCalculationDocument
        {
            Id = 1,
            PeriodMonth = new DateOnly(2026, 12, 1),
            DocumentNumber = "РС000001",
            DocumentNumberYear = 2026,
            Status = ServiceCostCalculationStatus.InProgress,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.ServiceCostCalculationDocuments.Add(_document);
        _dbContext.SaveChanges();
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task BuildAsync_UsesLongestPathAndSupportsMultipleRootsAndParents()
    {
        _client.Pairs =
        [
            Pair(1, "Корень A", 2, "Узел B", 2),
            Pair(2, "Узел B", 4, "Общий D", 3),
            Pair(3, "Корень C", 4, "Общий D", 3)
        ];

        await _builder.BuildAsync(_document);
        await _dbContext.SaveChangesAsync();

        var entries = await _dbContext.ExpenseDistributionHierarchyRegisterEntries
            .OrderBy(x => x.Level)
            .ThenBy(x => x.SubdivisionId)
            .ThenBy(x => x.ParentSubdivisionId)
            .ToListAsync();
        Assert.Equal(5, entries.Count);
        Assert.Equal(1, Assert.Single(entries, x => x.SubdivisionId == 1).Level);
        Assert.Null(Assert.Single(entries, x => x.SubdivisionId == 1).ParentSubdivisionId);
        Assert.Equal(1, Assert.Single(entries, x => x.SubdivisionId == 3).Level);
        Assert.Equal(2, Assert.Single(entries, x => x.SubdivisionId == 2).Level);
        Assert.Equal(
            [3, 3],
            entries.Where(x => x.SubdivisionId == 4).Select(x => x.Level).ToList());
        Assert.Equal(3, entries.Single(
            x => x.SubdivisionId == 4 && x.ParentSubdivisionId == 2).Level);
        Assert.Equal(3, entries.Single(
            x => x.SubdivisionId == 4 && x.ParentSubdivisionId == 3).Level);
    }

    [Fact]
    public async Task BuildAsync_RejectsCycleWithoutWritingHierarchy()
    {
        _client.Pairs =
        [
            Pair(1, "A", 2, "B", null),
            Pair(2, "B", 1, "A", null)
        ];

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _builder.BuildAsync(_document));

        Assert.Contains("цикл", exception.Message);
        Assert.Empty(await _dbContext.ExpenseDistributionHierarchyRegisterEntries.ToListAsync());
    }

    [Fact]
    public async Task HierarchyService_ReturnsReadyDirectedGraph()
    {
        _client.Pairs =
        [
            Pair(1, "A", 2, "B", 2),
            Pair(1, "A", 3, "C", 2)
        ];
        await _builder.BuildAsync(_document);
        await _dbContext.SaveChangesAsync();
        var service = new ServiceCostCalculationHierarchyService(_dbContext);

        var graph = await service.GetAsync(_document.Id);

        Assert.NotNull(graph);
        Assert.Equal(3, graph!.Nodes.Count);
        Assert.Equal(1, graph.Nodes.Single(x => x.SubdivisionId == 1).Level);
        Assert.All(
            graph.Nodes.Where(x => x.SubdivisionId != 1),
            x => Assert.Equal(2, x.Level));
        Assert.Equal(2, graph.Edges.Count);
    }

    private static ExpenseDistributionPair Pair(
        int sourceId,
        string sourceName,
        int recipientId,
        string recipientName,
        int? recipientLevel = null) =>
        new(sourceId, sourceName, recipientId, recipientName, recipientLevel);

    private sealed class FakeRegisterClient : IExpenseDistributionRegisterClient
    {
        public IReadOnlyList<ExpenseDistributionPair> Pairs { get; set; } = [];

        public Task<IReadOnlyList<ExpenseDistributionPair>> GetMonthPairsAsync(
            int year,
            int month,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Pairs);
    }
}
