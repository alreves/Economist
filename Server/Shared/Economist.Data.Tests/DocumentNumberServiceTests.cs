using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Tests;

public class DocumentNumberServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly MutableTimeProvider _timeProvider = new(
        new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero));
    private readonly DocumentNumberService _service;

    public DocumentNumberServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _service = new DocumentNumberService(_dbContext, _timeProvider);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateDocumentNumberAsync_UsesPrefixAndSixDigitSequence()
    {
        var incomeFirst = await _service.CreateDocumentNumberAsync(
            1,
            DocumentType.IncomeExpensesInput,
            IncomeExpensesTypes.Income);
        var incomeSecond = await _service.CreateDocumentNumberAsync(
            2,
            DocumentType.IncomeExpensesInput,
            IncomeExpensesTypes.Income);
        var expense = await _service.CreateDocumentNumberAsync(
            3,
            DocumentType.IncomeExpensesInput,
            IncomeExpensesTypes.Expenses);
        var fixedExpense = await _service.CreateDocumentNumberAsync(
            4,
            DocumentType.ConditionallyFixedExpense);
        var characteristic = await _service.CreateDocumentNumberAsync(
            5,
            DocumentType.SubdivisionCharacteristicDocument);
        var task = await _service.CreateDocumentNumberAsync(
            6,
            DocumentType.SubdivisionServiceProvisionDocument);
        var actualServiceQuantity = await _service.CreateDocumentNumberAsync(
            7,
            DocumentType.ActualServiceQuantityDocument);
        var serviceCostCalculation = await _service.CreateDocumentNumberAsync(
            8,
            DocumentType.ServiceCostCalculationDocument);

        Assert.Equal("ВД000001", incomeFirst.Number);
        Assert.Equal("ВД000002", incomeSecond.Number);
        Assert.Equal("ВР000001", expense.Number);
        Assert.Equal("УП000001", fixedExpense.Number);
        Assert.Equal("ХР000001", characteristic.Number);
        Assert.Equal("ОУ000001", task.Number);
        Assert.Equal("КУ000001", actualServiceQuantity.Number);
        Assert.Equal("РС000001", serviceCostCalculation.Number);
        Assert.All(
            new[]
            {
                incomeFirst,
                incomeSecond,
                expense,
                fixedExpense,
                characteristic,
                task,
                actualServiceQuantity,
                serviceCostCalculation
            },
            item => Assert.Equal(2026, item.Year));
    }

    [Fact]
    public async Task CreateDocumentNumberAsync_ResetsSequenceInNewCalendarYear()
    {
        var decemberFirst = await _service.CreateDocumentNumberAsync(
            1,
            DocumentType.IncomeExpensesInput,
            IncomeExpensesTypes.Income);
        var decemberSecond = await _service.CreateDocumentNumberAsync(
            2,
            DocumentType.IncomeExpensesInput,
            IncomeExpensesTypes.Income);
        _timeProvider.Now = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var january = await _service.CreateDocumentNumberAsync(
            3,
            DocumentType.IncomeExpensesInput,
            IncomeExpensesTypes.Income);

        Assert.Equal("ВД000001", decemberFirst.Number);
        Assert.Equal("ВД000002", decemberSecond.Number);
        Assert.Equal("ВД000001", january.Number);
        Assert.Equal(2027, january.Year);
        Assert.Equal(3, await _dbContext.DocumentNumberRegistries.CountAsync());
    }

    [Fact]
    public async Task CreateDocumentNumberAsync_UsesConfiguredBusinesTimezoneForNewYear()
    {
        _timeProvider.Now = new DateTimeOffset(2026, 12, 31, 22, 30, 0, TimeSpan.Zero);

        var allocation = await _service.CreateDocumentNumberAsync(
            1,
            DocumentType.IncomeExpensesInput,
            IncomeExpensesTypes.Income);

        Assert.Equal(2027, allocation.Year);
        Assert.Equal("ВД000001", allocation.Number);
    }

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
