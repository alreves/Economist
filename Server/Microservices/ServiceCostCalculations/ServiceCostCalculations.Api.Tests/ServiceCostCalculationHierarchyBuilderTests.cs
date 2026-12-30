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
    private readonly FakeLedgerClient _ledger = new();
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
        var service = new ServiceCostCalculationHierarchyService(_dbContext, _ledger);

        var graph = await service.GetAsync(_document.Id);

        Assert.NotNull(graph);
        Assert.Equal(3, graph!.Nodes.Count);
        Assert.Equal(1, graph.Nodes.Single(x => x.SubdivisionId == 1).Level);
        Assert.All(
            graph.Nodes.Where(x => x.SubdivisionId != 1),
            x => Assert.Equal(2, x.Level));
        Assert.Equal(2, graph.Edges.Count);
    }

    [Fact]
    public async Task HierarchyService_ReturnsFinalTotalsAndTransferAmounts()
    {
        _client.Pairs =
        [
            Pair(1, "A", 2, "B", 2)
        ];
        await _builder.BuildAsync(_document);
        await _dbContext.SaveChangesAsync();
        _ledger.Entries =
        [
            Ledger("IncomeExpensesInput", 100, 1, "A", 1, 1, 100m),
            Ledger("ConditionallyFixedExpense", 101, 1, "A", 2, 1, 400m),
            Ledger(
                "ServiceCostCalculationDocument",
                _document.Id,
                1,
                "A",
                2,
                2,
                -300m,
                1,
                "A"),
            Ledger(
                "ServiceCostCalculationDocument",
                _document.Id,
                2,
                "B",
                2,
                2,
                300m,
                1,
                "A"),
            Ledger("ServiceCostCalculationDocument", 999, 2, "B", 2, 2, 999m, 1, "A"),
            Ledger("IncomeExpensesInput", 102, 2, "B", 1, 1, 300m),
            Ledger("ConditionallyFixedExpense", 103, 2, "B", 2, 1, 700m)
        ];
        var service = new ServiceCostCalculationHierarchyService(_dbContext, _ledger);

        var graph = await service.GetAsync(_document.Id);

        Assert.NotNull(graph);
        var source = graph!.Nodes.Single(x => x.SubdivisionId == 1);
        Assert.Equal(100m, source.IncomeTotal);
        Assert.Equal(400m, source.OwnExpenseTotal);
        Assert.Equal(-300m, source.IndirectExpenseTotal);
        Assert.Equal(100m, source.ExpenseTotal);
        var sourceArticle = Assert.Single(source.ExpenseArticles);
        Assert.Equal(100m, sourceArticle.TotalAmount);
        Assert.Equal(400m, sourceArticle.OwnAmount);
        Assert.Equal(-300m, sourceArticle.IndirectAmount);
        Assert.Equal(100m, Assert.Single(source.IncomeArticles).TotalAmount);
        Assert.Equal(400m, source.IndirectCalculation.AvailableExpenseTotal);
        Assert.Equal(300m, source.IndirectCalculation.UncoveredAmount);
        Assert.Equal(300m, source.IndirectCalculation.ReversalAmount);
        Assert.Equal(0m, source.IndirectCalculation.FinancialResult);
        Assert.Empty(source.IndirectCalculation.IncomingTransfers);
        var outgoingTransfer = Assert.Single(source.IndirectCalculation.OutgoingTransfers);
        Assert.Equal(2, outgoingTransfer.RelatedSubdivisionId);
        Assert.Equal(300m, outgoingTransfer.Amount);
        var recipient = graph.Nodes.Single(x => x.SubdivisionId == 2);
        Assert.Equal(300m, recipient.IncomeTotal);
        Assert.Equal(700m, recipient.OwnExpenseTotal);
        Assert.Equal(1299m, recipient.IndirectExpenseTotal);
        Assert.Equal(1999m, recipient.ExpenseTotal);
        Assert.Equal(1000m, recipient.IndirectCalculation.AvailableExpenseTotal);
        Assert.Equal(700m, recipient.IndirectCalculation.UncoveredAmount);
        Assert.Equal(-1699m, recipient.IndirectCalculation.FinancialResult);
        var incomingTransfer = Assert.Single(recipient.IndirectCalculation.IncomingTransfers);
        Assert.Equal(1, incomingTransfer.RelatedSubdivisionId);
        Assert.Equal(300m, incomingTransfer.Amount);
        Assert.Equal(300m, Assert.Single(graph.Edges).TransferAmount);
    }

    private static ExpenseDistributionPair Pair(
        int sourceId,
        string sourceName,
        int recipientId,
        string recipientName,
        int? recipientLevel = null) =>
        new(sourceId, sourceName, recipientId, recipientName, recipientLevel);

    private static RegisterLedgerEntry Ledger(
        string documentType,
        ulong documentId,
        int subdivisionId,
        string subdivisionName,
        int typeId,
        int kindId,
        decimal amount,
        int sourceSubdivisionId = 0,
        string? sourceSubdivisionName = null) =>
        new(
            documentType,
            documentId,
            subdivisionId,
            subdivisionName,
            1,
            "Article",
            typeId,
            kindId,
            amount,
            sourceSubdivisionId,
            sourceSubdivisionName);

    private sealed class FakeRegisterClient : IExpenseDistributionRegisterClient
    {
        public IReadOnlyList<ExpenseDistributionPair> Pairs { get; set; } = [];

        public Task<IReadOnlyList<ExpenseDistributionPair>> GetMonthPairsAsync(
            int year,
            int month,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Pairs);
    }

    private sealed class FakeLedgerClient : IRegisterLedgerClient
    {
        public IReadOnlyList<RegisterLedgerEntry> Entries { get; set; } = [];

        public Task<IReadOnlyList<RegisterLedgerEntry>> GetMonthEntriesAsync(
            int year,
            int month,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Entries);
    }
}
