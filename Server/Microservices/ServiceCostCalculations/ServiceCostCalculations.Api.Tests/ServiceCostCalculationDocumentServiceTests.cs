using System.Text.Json;
using Economist.Documents;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.Api.Services;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Tests;

public class ServiceCostCalculationDocumentServiceTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);
    private readonly ServiceCostCalculationsDbContext _dbContext;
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
            new DocumentNumberService(_dbContext));
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAsync_StoresOnlyDocumentHeader()
    {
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
        Assert.Equal("Анна Смирнова", created.CreatedBy);
        Assert.Single(await _dbContext.ServiceCostCalculationDocuments.ToListAsync());
        Assert.Empty(await _dbContext.OutboxMessages.ToListAsync());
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
        Assert.NotNull(form);
        Assert.Equal("Анна Смирнова", form!.CreatedBy);
        Assert.Equal(1, form.StatusId);
        Assert.Empty(form.ExecutionStages);
        Assert.Equal("Новый", form.StatusName);
        Assert.NotNull(createForm);
        Assert.Equal(new DateOnly(2027, 1, 1), createForm!.PeriodMonth);
        Assert.Equal(1, createForm.StatusId);
    }

    [Fact]
    public async Task UpdateAsync_ChangesMonthWithoutCreatingResultData()
    {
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
        Assert.Equal("Анна Смирнова", updated.CreatedBy);
        Assert.Equal("Борис Иванов", updated.UpdatedBy);
        Assert.Null(await _service.GetByMonthAsync(2026, 12));
        Assert.NotNull(await _service.GetByMonthAsync(2027, 1));
        Assert.Empty(await _dbContext.OutboxMessages.ToListAsync());
    }

    [Fact]
    public async Task DeleteAsync_RemovesDocument()
    {
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });

        Assert.True(await _service.DeleteAsync(created.Id));
        Assert.Empty(await _dbContext.ServiceCostCalculationDocuments.ToListAsync());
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
        var message = Deserialize<ServiceCostCalculationRequestedEvent>(outbox.Payload);
        Assert.Equal(created.Id, message.DocumentId);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RequestProcessingAsync(created.Id));
        Assert.Single(await _dbContext.OutboxMessages.ToListAsync());
    }

    [Fact]
    public async Task ProcessingHandler_WritesCalculationOnlyToRegisterAndCompletes()
    {
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });
        var command = await QueueProcessingAsync(created.Id);
        var calculator = new FakeCalculator(
        [
            new RegisterDocumentLine(
                11,
                "Терапия",
                5,
                "Стоимость услуг",
                2,
                1250.50m,
                (int)IncomeExpenseKind.Own,
                10,
                "Source")
        ]);
        var processor = new ServiceCostCalculationProcessor(
            _dbContext,
            new FakeHierarchyBuilder(),
            calculator,
            NullLogger<ServiceCostCalculationProcessor>.Instance);

        await processor.ProcessAsync(command);
        await processor.ProcessAsync(command);

        var processed = await _service.GetByIdAsync(created.Id);
        Assert.NotNull(processed);
        Assert.Equal(3, processed!.StatusId);
        Assert.Equal("Обработан", processed.StatusName);
        var registerOutbox = await _dbContext.OutboxMessages.SingleAsync(
            x => x.Topic == MessagingTopics.IncomeExpensesRegister);
        var registerEvent = Deserialize<RegisterDocumentChangedEvent>(
            registerOutbox.Payload);
        Assert.Equal(
            DocumentType.ServiceCostCalculationDocument.ToString(),
            registerEvent.DocumentType);
        Assert.Equal(created.Id, registerEvent.DocumentId);
        Assert.Equal(created.DocumentNumber, registerEvent.DocumentNumber);
        Assert.False(registerEvent.Deleted);
        Assert.Equal(created.PeriodMonth, registerEvent.OperationDate);
        var line = Assert.Single(registerEvent.Lines);
        Assert.Equal(11, line.SubdivisionId);
        Assert.Equal(1250.50m, line.Amount);
        Assert.Equal(10, line.SourceSubdivisionId);
        Assert.Equal("Source", line.SourceSubdivisionName);
        Assert.Equal(2, await _dbContext.OutboxMessages.CountAsync());
        var stages = await _dbContext.ServiceCostCalculationExecutionStages
            .Where(x => x.ServiceCostCalculationDocumentId == created.Id)
            .OrderBy(x => x.Id)
            .ToListAsync();
        Assert.Equal(4, stages.Count);
        Assert.Equal(
            ["prepare", "hierarchy", "calculation", "register"],
            stages.Select(x => x.StageCode).ToArray());
        Assert.All(stages, stage =>
        {
            Assert.Equal(ServiceCostCalculationStageStatus.Completed, stage.Status);
            Assert.Equal(1, stage.Attempts);
            Assert.Equal(0, stage.FailureCount);
            Assert.Null(stage.ErrorMessage);
            Assert.NotNull(stage.Message);
        });
        var activity = Assert.Single(await _service.GetActivityAsync());
        Assert.Equal("Обработан", activity.StatusName);
        Assert.NotNull(activity.CompletedAtUtc);
        Assert.Null(activity.ErrorMessage);
        Assert.False(activity.CanRetry);
    }

    [Fact]
    public async Task ProcessingHandler_RecordsFailedStageAndRetryAttempts()
    {
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });
        var command = await QueueProcessingAsync(created.Id);
        var calculator = new FakeCalculator(
            [],
            new InvalidOperationException("Ошибка тестового расчёта"));
        var processor = new ServiceCostCalculationProcessor(
            _dbContext,
            new FakeHierarchyBuilder(),
            calculator,
            NullLogger<ServiceCostCalculationProcessor>.Instance);

        var first = await Assert.ThrowsAsync<InvalidOperationException>(
            () => processor.ProcessAsync(command));
        var second = await Assert.ThrowsAsync<InvalidOperationException>(
            () => processor.ProcessAsync(command));

        Assert.Equal("Ошибка тестового расчёта", first.Message);
        Assert.Equal("Ошибка тестового расчёта", second.Message);
        var stages = await _service.GetExecutionStagesAsync(created.Id);
        var failed = Assert.Single(stages, x => x.StageCode == "calculation");
        Assert.Equal((int)ServiceCostCalculationStageStatus.Failed, failed.StatusId);
        Assert.Equal(2, failed.Attempts);
        Assert.Equal(2, failed.FailureCount);
        Assert.Contains("Ошибка тестового расчёта", failed.ErrorMessage);
        Assert.NotNull(failed.ErrorOccurredAtUtc);
        var form = await new ServiceCostCalculationWorkspaceService(_service)
            .GetFormAsync(created.Id, null);
        Assert.NotNull(form);
        Assert.Contains(form!.ExecutionStages, x => x.StageCode == "calculation");
        var document = await _service.GetByIdAsync(created.Id);
        Assert.NotNull(document);
        Assert.Equal("Новый", document!.StatusName);

        var activity = Assert.Single(await _service.GetActivityAsync());
        Assert.Equal("Новый", activity.StatusName);
        Assert.True(activity.CanRetry);
        Assert.Contains("Ошибка тестового расчёта", activity.ErrorMessage);

        var retry = await _service.RequestProcessingAsync(created.Id);
        Assert.NotNull(retry);
        Assert.Equal("В обработке", retry!.StatusName);
        Assert.Equal(
            2,
            await _dbContext.OutboxMessages.CountAsync(
                x => x.Topic == MessagingTopics.ServiceCostCalculationCommands));
    }

    [Fact]
    public async Task DeleteProcessedDocument_PublishesRegisterTombstone()
    {
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });
        var command = await QueueProcessingAsync(created.Id);
        var processor = new ServiceCostCalculationProcessor(
            _dbContext,
            new FakeHierarchyBuilder(),
            new FakeCalculator([]),
            NullLogger<ServiceCostCalculationProcessor>.Instance);
        await processor.ProcessAsync(command);

        Assert.True(await _service.DeleteAsync(created.Id));

        Assert.Empty(await _dbContext.ServiceCostCalculationDocuments.ToListAsync());
        var registerMessages = await _dbContext.OutboxMessages
            .Where(x => x.Topic == MessagingTopics.IncomeExpensesRegister)
            .OrderBy(x => x.OccurredAt)
            .ToListAsync();
        var tombstone = Deserialize<RegisterDocumentChangedEvent>(
            registerMessages[^1].Payload);
        Assert.True(tombstone.Deleted);
        Assert.Empty(tombstone.Lines);
        Assert.Equal(created.Id, tombstone.DocumentId);
    }

    [Fact]
    public async Task UpdateProcessedDocument_RequiresCancellationBeforeEditing()
    {
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });
        var command = await QueueProcessingAsync(created.Id);
        var processor = new ServiceCostCalculationProcessor(
            _dbContext,
            new FakeHierarchyBuilder(),
            new FakeCalculator([]),
            NullLogger<ServiceCostCalculationProcessor>.Instance);
        await processor.ProcessAsync(command);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateAsync(
                created.Id,
                new SaveServiceCostCalculationDocumentDto
                {
                    PeriodMonth = new DateOnly(2027, 1, 1)
                }));

        Assert.Contains("отмените обработку", exception.Message);
        var document = await _service.GetByIdAsync(created.Id);
        Assert.NotNull(document);
        Assert.Equal(3, document!.StatusId);
        Assert.Equal(new DateOnly(2026, 12, 1), document.PeriodMonth);
    }

    [Fact]
    public async Task RequestCancellationAsync_QueuesSeparateCommandForProcessedDocument()
    {
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RequestCancellationAsync(created.Id));
        var processingCommand = await QueueProcessingAsync(created.Id);
        var processor = new ServiceCostCalculationProcessor(
            _dbContext,
            new FakeHierarchyBuilder(),
            new FakeCalculator([]),
            NullLogger<ServiceCostCalculationProcessor>.Instance);
        await processor.ProcessAsync(processingCommand);

        var result = await _service.RequestCancellationAsync(created.Id);

        Assert.NotNull(result);
        Assert.Equal(2, result!.StatusId);
        Assert.Equal("В обработке", result.StatusName);
        var outbox = await _dbContext.OutboxMessages.SingleAsync(
            x => x.Topic == MessagingTopics.ServiceCostCalculationCancellations);
        Assert.Equal(
            nameof(ServiceCostCalculationCancellationRequestedEvent),
            outbox.MessageType);
        var message = Deserialize<ServiceCostCalculationCancellationRequestedEvent>(
            outbox.Payload);
        Assert.Equal(created.Id, message.DocumentId);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RequestCancellationAsync(created.Id));
    }

    [Fact]
    public async Task CancellationProcessor_RemovesRegisterResultAndReturnsDocumentToNew()
    {
        var created = await _service.CreateAsync(
            new SaveServiceCostCalculationDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1)
            });
        var processingCommand = await QueueProcessingAsync(created.Id);
        var processingProcessor = new ServiceCostCalculationProcessor(
            _dbContext,
            new FakeHierarchyBuilder(),
            new FakeCalculator(
            [
                new RegisterDocumentLine(
                    11,
                    "Терапия",
                    5,
                    "Стоимость услуг",
                    2,
                    1250m,
                    (int)IncomeExpenseKind.Own)
            ]),
            NullLogger<ServiceCostCalculationProcessor>.Instance);
        await processingProcessor.ProcessAsync(processingCommand);
        await _service.RequestCancellationAsync(created.Id);
        var cancellationOutbox = await _dbContext.OutboxMessages.SingleAsync(
            x => x.Topic == MessagingTopics.ServiceCostCalculationCancellations);
        var cancellationMessage =
            Deserialize<ServiceCostCalculationCancellationRequestedEvent>(
                cancellationOutbox.Payload);
        var cancellationProcessor = new ServiceCostCalculationCancellationProcessor(
            _dbContext,
            NullLogger<ServiceCostCalculationCancellationProcessor>.Instance);

        await cancellationProcessor.CancelAsync(cancellationMessage);
        await cancellationProcessor.CancelAsync(cancellationMessage);

        var document = await _service.GetByIdAsync(created.Id);
        Assert.NotNull(document);
        Assert.Equal(1, document!.StatusId);
        Assert.Equal("Новый", document.StatusName);
        var registerMessages = await _dbContext.OutboxMessages
            .Where(x => x.Topic == MessagingTopics.IncomeExpensesRegister)
            .ToListAsync();
        var registerEvents = registerMessages
            .Select(x => Deserialize<RegisterDocumentChangedEvent>(x.Payload))
            .OrderBy(x => x.Version)
            .ToList();
        Assert.Equal(2, registerEvents.Count);
        Assert.False(registerEvents[0].Deleted);
        Assert.True(registerEvents[1].Deleted);
        Assert.Empty(registerEvents[1].Lines);
    }

    private async Task<ServiceCostCalculationRequestedEvent> QueueProcessingAsync(
        ulong documentId)
    {
        await _service.RequestProcessingAsync(documentId);
        var outbox = await _dbContext.OutboxMessages.SingleAsync(
            x => x.Topic == MessagingTopics.ServiceCostCalculationCommands);
        return Deserialize<ServiceCostCalculationRequestedEvent>(outbox.Payload);
    }

    private static T Deserialize<T>(string payload) =>
        JsonSerializer.Deserialize<T>(payload, JsonOptions)!;

    private sealed class FakeCalculator : IServiceCostCalculationCalculator
    {
        private readonly IReadOnlyList<RegisterDocumentLine> _lines;
        private readonly Exception? _exception;

        public FakeCalculator(
            IReadOnlyList<RegisterDocumentLine> lines,
            Exception? exception = null)
        {
            _lines = lines;
            _exception = exception;
        }

        public Task<IReadOnlyList<RegisterDocumentLine>> CalculateAsync(
            ulong documentId,
            DateOnly periodMonth,
            CancellationToken cancellationToken = default) =>
            _exception is null
                ? Task.FromResult(_lines)
                : Task.FromException<IReadOnlyList<RegisterDocumentLine>>(_exception);
    }

    private sealed class FakeHierarchyBuilder : IServiceCostCalculationHierarchyBuilder
    {
        public Task BuildAsync(
            ServiceCostCalculationDocument document,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
