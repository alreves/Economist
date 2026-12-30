using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Economist.Data.Tests;

public class ConditionallyFixedExpenseDocumentServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly ConditionallyFixedExpenseDocumentService _service;
    private readonly SubdivisionCharacteristicDocumentService _characteristicDocumentService;

    public ConditionallyFixedExpenseDocumentServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _service = new ConditionallyFixedExpenseDocumentService(_dbContext);
        _characteristicDocumentService = new SubdivisionCharacteristicDocumentService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAsync_DistributesAmountByCharacteristicAndWritesRegister()
    {
        var (subdivisions, characteristic, article) = await CreateBaseDataAsync();
        await CreateCharacteristicValuesAsync(
            new DateOnly(2026, 1, 1),
            characteristic.Id,
            [(subdivisions[0].Id, 50m), (subdivisions[1].Id, 30m), (subdivisions[2].Id, 20m)]);

        var created = await _service.CreateAsync(
            new SaveConditionallyFixedExpenseDocumentDto
            {
                OperationDate = new DateOnly(2026, 1, 15),
                ArticleId = article.Id,
                CharacteristicId = characteristic.Id,
                TotalAmount = 1000m,
                SubdivisionIds = subdivisions.Select(x => x.Id).ToList()
            },
            createdBy: "Анна Смирнова");

        Assert.Equal(1000m, created.TotalAmount);
        Assert.Equal(3, created.Allocations.Count);
        Assert.Equal(500m, created.Allocations.Single(x => x.SubdivisionId == subdivisions[0].Id).Amount);
        Assert.Equal(300m, created.Allocations.Single(x => x.SubdivisionId == subdivisions[1].Id).Amount);
        Assert.Equal(200m, created.Allocations.Single(x => x.SubdivisionId == subdivisions[2].Id).Amount);
        Assert.Equal("Анна Смирнова", created.CreatedBy);

        var outbox = Assert.Single(await _dbContext.OutboxMessages.AsNoTracking().ToListAsync());
        var integrationEvent = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            outbox.Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(created.Id, integrationEvent.DocumentId);
        Assert.Equal(3, integrationEvent.Lines.Count);
        Assert.Equal(1000m, integrationEvent.Lines.Sum(x => x.Amount));
        Assert.All(integrationEvent.Lines, x => Assert.Equal(2, x.TypeId));
        Assert.All(integrationEvent.Lines, x =>
        {
            Assert.Equal(x.SubdivisionId, x.SourceSubdivisionId);
            Assert.Equal(x.SubdivisionName, x.SourceSubdivisionName);
        });
    }

    [Fact]
    public async Task CreateAsync_DistributesRoundingRemainderWithoutChangingTotal()
    {
        var (subdivisions, characteristic, article) = await CreateBaseDataAsync();
        await CreateCharacteristicValuesAsync(
            new DateOnly(2026, 1, 1),
            characteristic.Id,
            [(subdivisions[0].Id, 1m), (subdivisions[1].Id, 1m), (subdivisions[2].Id, 1m)]);

        var created = await _service.CreateAsync(new SaveConditionallyFixedExpenseDocumentDto
        {
            OperationDate = new DateOnly(2026, 1, 15),
            ArticleId = article.Id,
            CharacteristicId = characteristic.Id,
            TotalAmount = 100m,
            SubdivisionIds = subdivisions.Select(x => x.Id).ToList()
        });

        Assert.Equal(100m, created.Allocations.Sum(x => x.Amount));
        Assert.Equal(33.34m, created.Allocations.Single(x => x.SubdivisionId == subdivisions[0].Id).Amount);
        Assert.Equal(33.33m, created.Allocations.Single(x => x.SubdivisionId == subdivisions[1].Id).Amount);
        Assert.Equal(33.33m, created.Allocations.Single(x => x.SubdivisionId == subdivisions[2].Id).Amount);
    }

    [Fact]
    public async Task CreateAsync_UsesLatestCharacteristicValueOnDocumentDate()
    {
        var (subdivisions, characteristic, article) = await CreateBaseDataAsync();
        await CreateCharacteristicValuesAsync(
            new DateOnly(2026, 1, 1),
            characteristic.Id,
            [(subdivisions[0].Id, 100m), (subdivisions[1].Id, 100m)]);
        await CreateCharacteristicValuesAsync(
            new DateOnly(2026, 2, 1),
            characteristic.Id,
            [(subdivisions[0].Id, 300m), (subdivisions[1].Id, 100m)]);

        var january = await _service.CreateAsync(new SaveConditionallyFixedExpenseDocumentDto
        {
            OperationDate = new DateOnly(2026, 1, 31),
            ArticleId = article.Id,
            CharacteristicId = characteristic.Id,
            TotalAmount = 200m,
            SubdivisionIds = [subdivisions[0].Id, subdivisions[1].Id]
        });
        var february = await _service.CreateAsync(new SaveConditionallyFixedExpenseDocumentDto
        {
            OperationDate = new DateOnly(2026, 2, 1),
            ArticleId = article.Id,
            CharacteristicId = characteristic.Id,
            TotalAmount = 400m,
            SubdivisionIds = [subdivisions[0].Id, subdivisions[1].Id]
        });

        Assert.Equal(100m, january.Allocations.Single(x => x.SubdivisionId == subdivisions[0].Id).Amount);
        Assert.Equal(300m, february.Allocations.Single(x => x.SubdivisionId == subdivisions[0].Id).Amount);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenCharacteristicValueIsMissing()
    {
        var (subdivisions, characteristic, article) = await CreateBaseDataAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveConditionallyFixedExpenseDocumentDto
            {
                OperationDate = new DateOnly(2026, 1, 15),
                ArticleId = article.Id,
                CharacteristicId = characteristic.Id,
                TotalAmount = 100m,
                SubdivisionIds = [subdivisions[0].Id]
            }));

        Assert.Empty(await _dbContext.ConditionallyFixedExpenseDocuments.ToListAsync());
        Assert.Empty(await _dbContext.IncomeExpensesRegisterEntries.ToListAsync());
    }

    [Fact]
    public async Task UpdateAndDelete_RecalculateAndRemoveRegisterEntries()
    {
        var (subdivisions, characteristic, article) = await CreateBaseDataAsync();
        await CreateCharacteristicValuesAsync(
            new DateOnly(2026, 1, 1),
            characteristic.Id,
            [(subdivisions[0].Id, 300m), (subdivisions[1].Id, 100m)]);
        var created = await _service.CreateAsync(new SaveConditionallyFixedExpenseDocumentDto
        {
            OperationDate = new DateOnly(2026, 1, 15),
            ArticleId = article.Id,
            CharacteristicId = characteristic.Id,
            TotalAmount = 400m,
            SubdivisionIds = [subdivisions[0].Id, subdivisions[1].Id]
        });

        var updated = await _service.UpdateAsync(
            created.Id,
            new SaveConditionallyFixedExpenseDocumentDto
            {
                OperationDate = new DateOnly(2026, 1, 20),
                ArticleId = article.Id,
                CharacteristicId = characteristic.Id,
                TotalAmount = 800m,
                SubdivisionIds = [subdivisions[0].Id, subdivisions[1].Id]
            },
            updatedBy: "Борис Иванов");

        Assert.NotNull(updated);
        Assert.Equal("Борис Иванов", updated!.UpdatedBy);
        Assert.Equal(600m, updated.Allocations.Single(x => x.SubdivisionId == subdivisions[0].Id).Amount);
        Assert.Equal(200m, updated.Allocations.Single(x => x.SubdivisionId == subdivisions[1].Id).Amount);
        Assert.Equal(2, await _dbContext.OutboxMessages.CountAsync());

        var deleted = await _service.DeleteAsync(created.Id);

        Assert.True(deleted);
        Assert.Empty(await _dbContext.ConditionallyFixedExpenseDocuments.ToListAsync());
        Assert.Empty(await _dbContext.ConditionallyFixedExpenseAllocations.ToListAsync());
        var outbox = await _dbContext.OutboxMessages
            .AsNoTracking()
            .OrderBy(x => x.OccurredAt)
            .ToListAsync();
        Assert.Equal(3, outbox.Count);
        var deletion = JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
            outbox[^1].Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.True(deletion.Deleted);
    }

    private async Task<(List<Subdivision> Subdivisions, SubdivisionCharacteristic Characteristic, IncomeExpensesItem Article)>
        CreateBaseDataAsync()
    {
        var subdivisions = new[]
        {
            new Subdivision { Name = "Корпус 1", CreatedAt = DateTime.UtcNow },
            new Subdivision { Name = "Корпус 2", CreatedAt = DateTime.UtcNow },
            new Subdivision { Name = "Корпус 3", CreatedAt = DateTime.UtcNow }
        }.ToList();
        var characteristic = new SubdivisionCharacteristic
        {
            Name = "Площадь",
            Unit = "м²",
            CreatedAt = DateTime.UtcNow
        };
        var article = new IncomeExpensesItem
        {
            Name = "Аренда и содержание",
            TypeId = IncomeExpensesTypes.Expenses,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.Subdivisions.AddRange(subdivisions);
        _dbContext.SubdivisionCharacteristics.Add(characteristic);
        _dbContext.IncomeExpensesItems.Add(article);
        await _dbContext.SaveChangesAsync();
        return (subdivisions, characteristic, article);
    }

    private async Task CreateCharacteristicValuesAsync(
        DateOnly effectiveDate,
        int characteristicId,
        IEnumerable<(int SubdivisionId, decimal Value)> values)
    {
        await _characteristicDocumentService.CreateAsync(new SaveSubdivisionCharacteristicDocumentDto
        {
            EffectiveDate = effectiveDate,
            Lines = values.Select(value => new SaveSubdivisionCharacteristicDocumentLineDto
            {
                SubdivisionId = value.SubdivisionId,
                CharacteristicId = characteristicId,
                Value = value.Value
            }).ToList()
        });
    }
}
