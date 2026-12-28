using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Tests;

public class DocumentIdServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly DocumentIdService _service;

    public DocumentIdServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _service = new DocumentIdService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateDocumentIdAsync_EncodesTypeAndKeepsIndependentSequences()
    {
        var incomeFirst = await _service.CreateDocumentIdAsync(DocumentType.IncomeExpensesInput);
        var fixedFirst = await _service.CreateDocumentIdAsync(DocumentType.ConditionallyFixedExpense);
        var characteristic = await _service.CreateDocumentIdAsync(
            DocumentType.SubdivisionCharacteristicDocument);
        var task = await _service.CreateDocumentIdAsync(
            DocumentType.SubdivisionTaskPerformanceDocument);
        var incomeSecond = await _service.CreateDocumentIdAsync(DocumentType.IncomeExpensesInput);

        Assert.Equal(DocumentType.IncomeExpensesInput, _service.GetDocumentType(incomeFirst));
        Assert.Equal(DocumentType.ConditionallyFixedExpense, _service.GetDocumentType(fixedFirst));
        Assert.Equal(DocumentType.SubdivisionCharacteristicDocument, _service.GetDocumentType(characteristic));
        Assert.Equal(DocumentType.SubdivisionTaskPerformanceDocument, _service.GetDocumentType(task));
        Assert.Equal(1UL, _service.GetLocalId(incomeFirst));
        Assert.Equal(1UL, _service.GetLocalId(fixedFirst));
        Assert.Equal(2UL, _service.GetLocalId(incomeSecond));
        Assert.All(new[] { incomeFirst, fixedFirst, characteristic, task, incomeSecond }, id =>
            Assert.True(id > 0));
        Assert.Equal(
            (int)DocumentType.ConditionallyFixedExpense,
            (int)((fixedFirst >> DocumentIdService.TypeShift) & DocumentIdService.TypeMask));
    }

    [Fact]
    public void GetDocumentType_Throws_WhenTypeBitsAreUnknown()
    {
        var invalidId = 500UL << DocumentIdService.TypeShift;

        Assert.Throws<ArgumentException>(() => _service.GetDocumentType(invalidId));
    }
}
