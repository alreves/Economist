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
        var serviceProvision = await _service.CreateDocumentIdAsync(
            DocumentType.SubdivisionServiceProvisionDocument);
        var actualServiceQuantity = await _service.CreateDocumentIdAsync(
            DocumentType.ActualServiceQuantityDocument);
        var incomeSecond = await _service.CreateDocumentIdAsync(DocumentType.IncomeExpensesInput);

        Assert.Equal(DocumentType.IncomeExpensesInput, _service.GetDocumentType(incomeFirst));
        Assert.Equal(DocumentType.ConditionallyFixedExpense, _service.GetDocumentType(fixedFirst));
        Assert.Equal(DocumentType.SubdivisionCharacteristicDocument, _service.GetDocumentType(characteristic));
        Assert.Equal(
            DocumentType.SubdivisionServiceProvisionDocument,
            _service.GetDocumentType(serviceProvision));
        Assert.Equal(
            DocumentType.ActualServiceQuantityDocument,
            _service.GetDocumentType(actualServiceQuantity));
        Assert.Equal(1UL, _service.GetLocalId(incomeFirst));
        Assert.Equal(1UL, _service.GetLocalId(fixedFirst));
        Assert.Equal(2UL, _service.GetLocalId(incomeSecond));
        Assert.All(
            new[]
            {
                incomeFirst,
                fixedFirst,
                characteristic,
                serviceProvision,
                actualServiceQuantity,
                incomeSecond
            },
            id =>
            Assert.True(id > 0));
        Assert.Equal(
            (int)DocumentType.ConditionallyFixedExpense,
            (int)((fixedFirst >> DocumentIdCodec.TypeShift) & DocumentIdCodec.TypeMask));
    }

    [Fact]
    public void DocumentTypeValues_AreUniquePositiveSystemCodes()
    {
        var values = Enum.GetValues<DocumentType>();

        Assert.NotEmpty(values);
        Assert.All(values, value => Assert.True((int)value > 0));
        Assert.Equal(values.Length, values.Select(value => (int)value).Distinct().Count());
        Assert.Equal(1, (int)DocumentType.IncomeExpensesInput);
        Assert.Equal(2, (int)DocumentType.ConditionallyFixedExpense);
        Assert.Equal(3, (int)DocumentType.SubdivisionCharacteristicDocument);
        Assert.Equal(4, (int)DocumentType.SubdivisionServiceProvisionDocument);
        Assert.Equal(5, (int)DocumentType.ActualServiceQuantityDocument);
        Assert.Equal(6, (int)DocumentType.ServiceCostCalculationDocument);
    }

    [Fact]
    public void GetDocumentType_Throws_WhenTypeBitsAreUnknown()
    {
        var invalidId = 500UL << DocumentIdCodec.TypeShift;

        Assert.Throws<ArgumentException>(() => _service.GetDocumentType(invalidId));
    }
}
