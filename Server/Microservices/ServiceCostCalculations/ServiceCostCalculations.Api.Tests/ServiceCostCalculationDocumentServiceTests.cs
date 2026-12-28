using System.Text.Json;
using Economist.Messaging;
using Economist.Documents;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Clients;
using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.Api.Services;
using ServiceCostCalculations.DataAccess;

namespace ServiceCostCalculations.Api.Tests;

public class ServiceCostCalculationDocumentServiceTests : IDisposable
{
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly FakeActualServiceQuantityClient _actualServiceQuantities = new();
    private readonly ServiceCostCalculationDocumentService _service;

    public ServiceCostCalculationDocumentServiceTests()
    {
        var options = new DbContextOptionsBuilder<ServiceCostCalculationsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ServiceCostCalculationsDbContext(options);
        _service = new ServiceCostCalculationDocumentService(
            _dbContext,
            new DocumentIdService(_dbContext),
            new DocumentNumberService(_dbContext),
            _actualServiceQuantities);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAsync_AggregatesActualQuantitiesForCalendarMonth()
    {
        _actualServiceQuantities.SetMonthTotals(2026, 12,
        [
            Total(10, "Хирургия", 4, "Перевязка", 11, "Терапия", 1.25m),
            Total(10, "Хирургия", 4, "Перевязка", 11, "Терапия", 0.5m),
            Total(10, "Хирургия", 4, "Перевязка", 12, "Лаборатория", 2.75m)
        ]);

        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 20)
            },
            createdBy: "Анна Смирнова");

        Assert.StartsWith("РС", created.DocumentNumber);
        Assert.Equal(DocumentType.ServiceCostCalculationDocument, DocumentIdCodec.GetDocumentType(created.Id));
        Assert.Equal(new DateOnly(2026, 12, 1), created.PeriodMonth);
        Assert.Equal(1, created.StatusId);
        Assert.Equal("Новый", created.StatusName);
        Assert.Equal(2, created.Lines.Count);
        Assert.Equal(1.75m, created.Lines.Single(x => x.RecipientSubdivisionId == 11).Quantity);
        Assert.Equal(4.5m, created.TotalQuantity);
        Assert.Equal("Анна Смирнова", created.CreatedBy);
    }

    [Fact]
    public async Task CreateAsync_RejectsSecondDocumentForSameMonth()
    {
        var model = new SaveServiceCostCalculationDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1)
        };

        var first = await _service.CreateAsync(model);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateAsync(model));
        Assert.Contains("уже создан", exception.Message);
        Assert.Equal(first.Id, Assert.Single(await _dbContext.ServiceCostCalculationDocuments.ToListAsync()).Id);
    }

    [Fact]
    public async Task Workspace_ReturnsDocumentSummaryAndIndependentForm()
    {
        _actualServiceQuantities.SetMonthTotals(2026, 12,
        [
            Total(10, "Хирургия", 4, "Перевязка", 11, "Терапия", 3.125m)
        ]);
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            },
            createdBy: "Анна Смирнова");
        var workspaceService = new ServiceCostCalculationWorkspaceService(_service);

        var workspace = await workspaceService.GetByMonthAsync(2026, 12);
        var form = await workspaceService.GetFormAsync(created.Id, null);
        var createForm = await workspaceService.GetFormAsync(
            null,
            new DateOnly(2027, 1, 1));

        Assert.NotNull(workspace.Document);
        Assert.Equal(created.Id, workspace.Document!.Id);
        Assert.Equal("Новый", workspace.Document.StatusName);
        Assert.Equal(1, workspace.Document.LineCount);
        Assert.Equal(3.125m, workspace.Document.TotalQuantity);
        Assert.NotNull(form);
        Assert.Equal("Анна Смирнова", form!.CreatedBy);
        Assert.Equal(1, form.StatusId);
        Assert.Equal("Новый", form.StatusName);
        Assert.Equal(3.125m, Assert.Single(form.Lines).Quantity);
        Assert.NotNull(createForm);
        Assert.Equal(new DateOnly(2027, 1, 1), createForm!.PeriodMonth);
        Assert.Equal(1, createForm.StatusId);
        Assert.Empty(createForm.Lines);
    }

    [Fact]
    public async Task UpdateAsync_RecalculatesSnapshotAndMovesMonth()
    {
        _actualServiceQuantities.SetMonthTotals(2026, 12,
        [
            Total(10, "Хирургия", 4, "Перевязка", 11, "Терапия", 1m)
        ]);
        _actualServiceQuantities.SetMonthTotals(2027, 1,
        [
            Total(10, "Хирургия", 4, "Перевязка", 12, "Лаборатория", 2.5m)
        ]);
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            },
            createdBy: "Анна Смирнова");

        var updated = await _service.UpdateAsync(
            created.Id,
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2027, 1, 1)
            },
            updatedBy: "Борис Иванов");

        Assert.NotNull(updated);
        Assert.Equal(new DateOnly(2027, 1, 1), updated!.PeriodMonth);
        Assert.Equal(1, updated.StatusId);
        Assert.Equal("Новый", updated.StatusName);
        Assert.Equal(12, Assert.Single(updated.Lines).RecipientSubdivisionId);
        Assert.Equal(2.5m, updated.TotalQuantity);
        Assert.Equal("Анна Смирнова", updated.CreatedBy);
        Assert.Equal("Борис Иванов", updated.UpdatedBy);
        Assert.Null(await _service.GetByMonthAsync(2026, 12));
        Assert.NotNull(await _service.GetByMonthAsync(2027, 1));
    }

    [Fact]
    public async Task DeleteAsync_RemovesDocumentAndSnapshotLines()
    {
        _actualServiceQuantities.SetMonthTotals(2026, 12,
        [
            Total(10, "Хирургия", 4, "Перевязка", 11, "Терапия", 1m)
        ]);
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });

        Assert.True(await _service.DeleteAsync(created.Id));
        Assert.Empty(await _dbContext.ServiceCostCalculationDocuments.ToListAsync());
        Assert.Empty(await _dbContext.ServiceCostCalculationLines.ToListAsync());
    }

    [Fact]
    public async Task RequestProcessingAsync_SetsInProgressAndPublishesOutboxCommand()
    {
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });

        var result = await _service.RequestProcessingAsync(created.Id);

        Assert.NotNull(result);
        Assert.Equal(2, result!.StatusId);
        Assert.Equal("В обработке", result.StatusName);
        var outbox = Assert.Single(await _dbContext.OutboxMessages.ToListAsync());
        Assert.Equal(MessagingTopics.ServiceCostCalculationCommands, outbox.Topic);
        Assert.Equal(nameof(ServiceCostCalculationRequestedEvent), outbox.MessageType);
        var message = JsonSerializer.Deserialize<ServiceCostCalculationRequestedEvent>(
            outbox.Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(message);
        Assert.Equal(created.Id, message!.DocumentId);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RequestProcessingAsync(created.Id));
        Assert.Single(await _dbContext.OutboxMessages.ToListAsync());
    }

    [Fact]
    public async Task ProcessingHandler_CompletesDocumentAndIgnoresDuplicateCommand()
    {
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });
        await _service.RequestProcessingAsync(created.Id);
        var message = JsonSerializer.Deserialize<ServiceCostCalculationRequestedEvent>(
            (await _dbContext.OutboxMessages.SingleAsync()).Payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var processor = new ServiceCostCalculationProcessor(
            _dbContext,
            NullLogger<ServiceCostCalculationProcessor>.Instance);

        await processor.ProcessAsync(message);
        await processor.ProcessAsync(message);

        var processed = await _service.GetByIdAsync(created.Id);
        Assert.NotNull(processed);
        Assert.Equal(3, processed!.StatusId);
        Assert.Equal("Обработан", processed.StatusName);
    }

    private static ActualServiceQuantityTotal Total(
        int sourceId,
        string sourceName,
        int serviceId,
        string serviceName,
        int recipientId,
        string recipientName,
        decimal quantity) =>
        new(
            sourceId,
            sourceName,
            serviceId,
            serviceName,
            recipientId,
            recipientName,
            quantity);

    private sealed class FakeActualServiceQuantityClient : IActualServiceQuantityClient
    {
        private readonly Dictionary<(int Year, int Month), IReadOnlyList<ActualServiceQuantityTotal>> _totals = [];

        public void SetMonthTotals(
            int year,
            int month,
            IReadOnlyList<ActualServiceQuantityTotal> totals)
        {
            _totals[(year, month)] = totals;
        }

        public Task<IReadOnlyList<ActualServiceQuantityTotal>> GetMonthTotalsAsync(
            int year,
            int month,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                _totals.TryGetValue((year, month), out var totals)
                    ? totals
                    : (IReadOnlyList<ActualServiceQuantityTotal>)[]);
    }
}
