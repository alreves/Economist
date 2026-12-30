using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Clients;
using ServiceCostCalculations.Api.Services;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Tests;

public class ServiceCostCalculationCalculatorTests : IDisposable
{
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly FakeRegisterClient _register = new();
    private readonly FakeActualServiceQuantityClient _actualServiceQuantities = new();
    private readonly FakeServiceProvisionClient _serviceProvision = new();
    private readonly ServiceCostCalculationCalculator _calculator;
    private readonly ServiceCostCalculationDocument _document;

    public ServiceCostCalculationCalculatorTests()
    {
        var options = new DbContextOptionsBuilder<ServiceCostCalculationsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ServiceCostCalculationsDbContext(options);
        _calculator = new ServiceCostCalculationCalculator(
            _dbContext,
            _register,
            _actualServiceQuantities,
            _serviceProvision);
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
        _dbContext.ExpenseDistributionHierarchyRegisterEntries.AddRange(
            Node(1, "Корень", null, 1),
            Node(10, "A", 1, 2),
            Node(11, "B", 10, 3),
            Node(12, "C", 10, 3),
            Node(13, "D", 11, 4));
        _dbContext.SaveChanges();
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CalculateAsync_DistributesFromTopLevelSubdivision()
    {
        await RemoveNodeAsync(11);
        await RemoveNodeAsync(12);
        await RemoveNodeAsync(13);
        _register.Entries =
        [
            Ledger(1, "Root", 1, "Expense", 2, 1, 500m)
        ];

        var lines = await _calculator.CalculateAsync(
            _document.Id,
            _document.PeriodMonth);

        Assert.Equal(2, lines.Count);
        Assert.Equal(-500m, Assert.Single(lines, x => x.SubdivisionId == 1).Amount);
        Assert.Equal(500m, Assert.Single(lines, x => x.SubdivisionId == 10).Amount);
    }

    [Fact]
    public async Task CalculateAsync_DistributesByProvidedServiceQuantityWhenConfigured()
    {
        await RemoveNodeAsync(13);
        _serviceProvision.Methods =
        [
            new ServiceProvisionMonthMethod(10, 2)
        ];
        _register.Entries =
        [
            Ledger(10, "A", 1, "Expense", 2, 1, 1000m),
            Ledger(11, "B", 1, "Income", 1, 1, 900m),
            Ledger(12, "C", 1, "Income", 1, 1, 100m)
        ];
        _actualServiceQuantities.Entries =
        [
            new ActualServiceQuantityTotal(10, "A", 1, "Service 1", 11, "B", 2m),
            new ActualServiceQuantityTotal(10, "A", 2, "Service 2", 11, "B", 1m),
            new ActualServiceQuantityTotal(10, "A", 1, "Service 1", 12, "C", 7m)
        ];

        var lines = await _calculator.CalculateAsync(
            _document.Id,
            _document.PeriodMonth);

        Assert.Equal(3, lines.Count);
        Assert.Equal(-1000m, Assert.Single(lines, x => x.SubdivisionId == 10).Amount);
        Assert.Equal(300m, Assert.Single(lines, x => x.SubdivisionId == 11).Amount);
        Assert.Equal(700m, Assert.Single(lines, x => x.SubdivisionId == 12).Amount);
    }

    [Fact]
    public async Task CalculateAsync_UsesProvidedServiceQuantitiesWithoutPlanDocument()
    {
        await RemoveNodeAsync(13);
        _register.Entries =
        [
            Ledger(10, "A", 1, "Expense", 2, 1, 1000m),
            Ledger(11, "B", 1, "Income", 1, 1, 900m),
            Ledger(12, "C", 1, "Income", 1, 1, 100m)
        ];
        _actualServiceQuantities.Entries =
        [
            new ActualServiceQuantityTotal(10, "A", 1, "Service", 11, "B", 2m),
            new ActualServiceQuantityTotal(10, "A", 1, "Service", 12, "C", 8m)
        ];

        var lines = await _calculator.CalculateAsync(
            _document.Id,
            _document.PeriodMonth);

        Assert.Equal(-1000m, Assert.Single(lines, x => x.SubdivisionId == 10).Amount);
        Assert.Equal(200m, Assert.Single(lines, x => x.SubdivisionId == 11).Amount);
        Assert.Equal(800m, Assert.Single(lines, x => x.SubdivisionId == 12).Amount);
    }

    [Fact]
    public async Task CalculateAsync_DoesNotAllocateToChildWithoutProvidedServices()
    {
        await RemoveNodeAsync(13);
        _serviceProvision.Methods =
        [
            new ServiceProvisionMonthMethod(10, 2)
        ];
        _register.Entries =
        [
            Ledger(10, "A", 1, "Expense", 2, 1, 100m),
            Ledger(11, "B", 1, "Income", 1, 1, 100m),
            Ledger(12, "C", 1, "Income", 1, 1, 100m)
        ];
        _actualServiceQuantities.Entries =
        [
            new ActualServiceQuantityTotal(10, "A", 1, "Service", 11, "B", 4m)
        ];

        var lines = await _calculator.CalculateAsync(
            _document.Id,
            _document.PeriodMonth);

        Assert.Equal(2, lines.Count);
        Assert.Equal(-100m, Assert.Single(lines, x => x.SubdivisionId == 10).Amount);
        Assert.Equal(100m, Assert.Single(lines, x => x.SubdivisionId == 11).Amount);
        Assert.DoesNotContain(lines, x => x.SubdivisionId == 12);
    }

    [Fact]
    public async Task CalculateAsync_FallsBackToIncomeWhenServiceQuantitiesAreMissing()
    {
        await RemoveNodeAsync(13);
        _serviceProvision.Methods =
        [
            new ServiceProvisionMonthMethod(10, 2)
        ];
        _register.Entries =
        [
            Ledger(10, "A", 1, "Expense", 2, 1, 1000m),
            Ledger(11, "B", 1, "Income", 1, 1, 200m),
            Ledger(12, "C", 1, "Income", 1, 1, 800m)
        ];

        var lines = await _calculator.CalculateAsync(
            _document.Id,
            _document.PeriodMonth);

        Assert.Equal(-1000m, Assert.Single(lines, x => x.SubdivisionId == 10).Amount);
        Assert.Equal(200m, Assert.Single(lines, x => x.SubdivisionId == 11).Amount);
        Assert.Equal(800m, Assert.Single(lines, x => x.SubdivisionId == 12).Amount);
    }

    [Fact]
    public async Task CalculateAsync_DistributesResidualsDownHierarchyWithReversals()
    {
        _register.Entries =
        [
            Ledger(10, "A", 1, "Статья", 2, 1, 1000m),
            Ledger(10, "A", 1, "Статья", 1, 1, 400m),
            Ledger(11, "B", 1, "Статья", 2, 1, 100m),
            Ledger(11, "B", 1, "Статья", 1, 1, 200m),
            Ledger(12, "C", 1, "Статья", 1, 1, 800m),
            Ledger(
                10,
                "A",
                1,
                "Статья",
                2,
                2,
                9999m,
                "ServiceCostCalculationDocument",
                _document.Id)
        ];

        var lines = await _calculator.CalculateAsync(
            _document.Id,
            _document.PeriodMonth);

        Assert.Equal(5, lines.Count);
        Assert.All(lines, line =>
        {
            Assert.Equal(2, line.TypeId);
            Assert.Equal((int)IncomeExpenseKind.Indirect, line.IncomeExpenseKindId);
            Assert.Equal(1, line.ArticleId);
        });
        Assert.Contains(lines, x => x.SubdivisionId == 10 && x.Amount == -600m);
        Assert.Contains(lines, x => x.SubdivisionId == 11 && x.Amount == 120m);
        Assert.Contains(lines, x => x.SubdivisionId == 12 && x.Amount == 480m);
        Assert.Contains(lines, x => x.SubdivisionId == 11 && x.Amount == -20m);
        Assert.Contains(lines, x => x.SubdivisionId == 13 && x.Amount == 20m);
        Assert.Equal(10, Assert.Single(
            lines,
            x => x.SubdivisionId == 10).SourceSubdivisionId);
        Assert.Equal(10, Assert.Single(
            lines,
            x => x.SubdivisionId == 12 && x.Amount == 480m).SourceSubdivisionId);
        Assert.Equal(11, Assert.Single(
            lines,
            x => x.SubdivisionId == 13).SourceSubdivisionId);
        Assert.Equal(0m, lines.Sum(x => x.Amount));
    }

    [Fact]
    public async Task CalculateAsync_PreservesExpenseArticlesWhenAllocating()
    {
        await RemoveNodeAsync(13);
        _register.Entries =
        [
            Ledger(10, "A", 1, "Статья 1", 2, 1, 600m),
            Ledger(10, "A", 2, "Статья 2", 2, 1, 400m),
            Ledger(10, "A", 1, "Статья 1", 1, 1, 400m),
            Ledger(11, "B", 1, "Статья 1", 1, 1, 100m),
            Ledger(12, "C", 1, "Статья 1", 1, 1, 100m)
        ];

        var lines = await _calculator.CalculateAsync(
            _document.Id,
            _document.PeriodMonth);

        Assert.Equal(6, lines.Count);
        Assert.Equal(-360m, Assert.Single(
            lines,
            x => x.SubdivisionId == 10 && x.ArticleId == 1).Amount);
        Assert.Equal(-240m, Assert.Single(
            lines,
            x => x.SubdivisionId == 10 && x.ArticleId == 2).Amount);
        Assert.Equal(180m, Assert.Single(
            lines,
            x => x.SubdivisionId == 11 && x.ArticleId == 1).Amount);
        Assert.Equal(120m, Assert.Single(
            lines,
            x => x.SubdivisionId == 11 && x.ArticleId == 2).Amount);
        Assert.Equal(0m, lines.Sum(x => x.Amount));
    }

    [Fact]
    public async Task CalculateAsync_UsesEqualSharesWhenChildrenHaveNoIncome()
    {
        await RemoveNodeAsync(13);
        _register.Entries =
        [
            Ledger(10, "A", 1, "Статья", 2, 1, 100m)
        ];

        var lines = await _calculator.CalculateAsync(
            _document.Id,
            _document.PeriodMonth);

        Assert.Equal(-100m, Assert.Single(
            lines,
            x => x.SubdivisionId == 10).Amount);
        Assert.Equal(50m, Assert.Single(
            lines,
            x => x.SubdivisionId == 11).Amount);
        Assert.Equal(50m, Assert.Single(
            lines,
            x => x.SubdivisionId == 12).Amount);
    }

    private ExpenseDistributionHierarchyRegisterEntry Node(
        int subdivisionId,
        string name,
        int? parentId,
        int level) => new()
    {
        ServiceCostCalculationDocumentId = _document.Id,
        PeriodMonth = _document.PeriodMonth,
        ParentSubdivisionId = parentId,
        SubdivisionId = subdivisionId,
        SubdivisionName = name,
        Level = level
    };

    private async Task RemoveNodeAsync(int subdivisionId)
    {
        var node = await _dbContext.ExpenseDistributionHierarchyRegisterEntries
            .SingleAsync(x => x.SubdivisionId == subdivisionId);
        _dbContext.ExpenseDistributionHierarchyRegisterEntries.Remove(node);
        await _dbContext.SaveChangesAsync();
    }

    private static RegisterLedgerEntry Ledger(
        int subdivisionId,
        string subdivisionName,
        int articleId,
        string articleName,
        int typeId,
        int kindId,
        decimal amount,
        string documentType = "IncomeExpensesInput",
        ulong documentId = 100) =>
        new(
            documentType,
            documentId,
            subdivisionId,
            subdivisionName,
            articleId,
            articleName,
            typeId,
            kindId,
            amount);

    private sealed class FakeRegisterClient : IRegisterLedgerClient
    {
        public IReadOnlyList<RegisterLedgerEntry> Entries { get; set; } = [];

        public Task<IReadOnlyList<RegisterLedgerEntry>> GetMonthEntriesAsync(
            int year,
            int month,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Entries);
    }

    private sealed class FakeActualServiceQuantityClient : IActualServiceQuantityClient
    {
        public IReadOnlyList<ActualServiceQuantityTotal> Entries { get; set; } = [];

        public Task<IReadOnlyList<ActualServiceQuantityTotal>> GetMonthTotalsAsync(
            int year,
            int month,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Entries);
    }

    private sealed class FakeServiceProvisionClient : IServiceProvisionClient
    {
        public IReadOnlyList<ServiceProvisionMonthMethod> Methods { get; set; } = [];

        public Task<IReadOnlyList<ServiceProvisionMonthMethod>> GetMonthMethodsAsync(
            int year,
            int month,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Methods);
    }
}
