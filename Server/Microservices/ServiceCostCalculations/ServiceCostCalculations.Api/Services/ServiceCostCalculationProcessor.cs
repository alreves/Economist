using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Register;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationProcessor : IServiceCostCalculationProcessor
{
    private const int MaxLogMessageLength = 4000;
    private const string PrepareStageCode = "prepare";
    private const string HierarchyStageCode = "hierarchy";
    private const string CalculationStageCode = "calculation";
    private const string RegisterStageCode = "register";
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly IServiceCostCalculationHierarchyBuilder _hierarchyBuilder;
    private readonly IServiceCostCalculationCalculator _calculator;
    private readonly ILogger<ServiceCostCalculationProcessor> _logger;

    public ServiceCostCalculationProcessor(
        ServiceCostCalculationsDbContext dbContext,
        IServiceCostCalculationHierarchyBuilder hierarchyBuilder,
        IServiceCostCalculationCalculator calculator,
        ILogger<ServiceCostCalculationProcessor> logger)
    {
        _dbContext = dbContext;
        _hierarchyBuilder = hierarchyBuilder;
        _calculator = calculator;
        _logger = logger;
    }

    public async Task ProcessAsync(
        ServiceCostCalculationRequestedEvent message,
        CancellationToken cancellationToken = default)
    {
        var document = await _dbContext.ServiceCostCalculationDocuments
            .FirstOrDefaultAsync(x => x.Id == message.DocumentId, cancellationToken);
        if (document is null)
        {
            _logger.LogWarning(
                "Service cost calculation document {DocumentId} no longer exists",
                message.DocumentId);
            return;
        }

        if (document.Status == ServiceCostCalculationStatus.Processed)
        {
            _logger.LogInformation(
                "Skipping duplicate processing command {CommandId} for document {DocumentId}",
                message.CommandId,
                message.DocumentId);
            return;
        }

        await ExecuteStageAsync(
            document.Id,
            message.CommandId,
            PrepareStageCode,
            "Подготовка обработки",
            async token =>
            {
                if (document.Status != ServiceCostCalculationStatus.InProgress)
                {
                    document.Status = ServiceCostCalculationStatus.InProgress;
                    document.UpdatedAt = DateTime.UtcNow;
                    await _dbContext.SaveChangesAsync(token);
                }

                return true;
            },
            _ => "Документ переведён в обработку.",
            cancellationToken);

        await ExecuteStageAsync(
            document.Id,
            message.CommandId,
            HierarchyStageCode,
            "Построение иерархии распределения",
            async token =>
            {
                await _hierarchyBuilder.BuildAsync(document, token);
                await _dbContext.SaveChangesAsync(token);
                return await _dbContext.ExpenseDistributionHierarchyRegisterEntries
                    .CountAsync(
                        x => x.ServiceCostCalculationDocumentId == document.Id,
                        token);
            },
            count => $"Иерархия сформирована. Записей иерархии: {count}.",
            cancellationToken);

        var lines = await ExecuteStageAsync(
            document.Id,
            message.CommandId,
            CalculationStageCode,
            "Расчёт и распределение косвенных расходов",
            token => _calculator.CalculateAsync(
                document.Id,
                document.PeriodMonth,
                token),
            calculatedLines => $"Расчёт выполнен. Сформировано строк: {calculatedLines.Count}.",
            cancellationToken);

        await ExecuteStageAsync(
            document.Id,
            message.CommandId,
            RegisterStageCode,
            "Формирование записей регистра",
            async token =>
            {
                var now = DateTime.UtcNow;
                ServiceCostCalculationRegisterOutboxFactory.AddMessage(
                    _dbContext,
                    document,
                    lines,
                    false,
                    now);
                document.Status = ServiceCostCalculationStatus.Processed;
                document.UpdatedAt = now;
                await _dbContext.SaveChangesAsync(token);
                return lines.Count;
            },
            count => $"Записи регистра подготовлены к публикации. Строк: {count}.",
            cancellationToken);
    }

    private async Task<T> ExecuteStageAsync<T>(
        ulong documentId,
        Guid commandId,
        string stageCode,
        string stageName,
        Func<CancellationToken, Task<T>> operation,
        Func<T, string> successMessage,
        CancellationToken cancellationToken)
    {
        var stage = await StartStageAsync(
            documentId,
            commandId,
            stageCode,
            stageName,
            cancellationToken);
        try
        {
            var result = await operation(cancellationToken);
            var now = DateTime.UtcNow;
            stage.Status = ServiceCostCalculationStageStatus.Completed;
            stage.Message = Truncate(successMessage(result), MaxLogMessageLength);
            stage.CompletedAtUtc = now;
            stage.LastUpdatedAtUtc = now;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            await RecordStageFailureAsync(stage.Id, ex);
            throw;
        }
    }

    private async Task<ServiceCostCalculationExecutionStage> StartStageAsync(
        ulong documentId,
        Guid commandId,
        string stageCode,
        string stageName,
        CancellationToken cancellationToken)
    {
        var stage = await _dbContext.ServiceCostCalculationExecutionStages
            .SingleOrDefaultAsync(
                x => x.ServiceCostCalculationDocumentId == documentId
                    && x.CommandId == commandId
                    && x.StageCode == stageCode,
                cancellationToken);
        var now = DateTime.UtcNow;
        if (stage is null)
        {
            stage = new ServiceCostCalculationExecutionStage
            {
                ServiceCostCalculationDocumentId = documentId,
                CommandId = commandId,
                StageCode = stageCode,
                StageName = stageName,
                Status = ServiceCostCalculationStageStatus.Running,
                Attempts = 1,
                StartedAtUtc = now,
                LastUpdatedAtUtc = now
            };
            _dbContext.ServiceCostCalculationExecutionStages.Add(stage);
        }
        else
        {
            stage.StageName = stageName;
            stage.Status = ServiceCostCalculationStageStatus.Running;
            stage.Message = null;
            stage.CompletedAtUtc = null;
            stage.Attempts += 1;
            stage.StartedAtUtc = now;
            stage.LastUpdatedAtUtc = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return stage;
    }

    private async Task RecordStageFailureAsync(long stageId, Exception exception)
    {
        _dbContext.ChangeTracker.Clear();
        var stage = await _dbContext.ServiceCostCalculationExecutionStages
            .SingleOrDefaultAsync(
                x => x.Id == stageId,
                CancellationToken.None);
        if (stage is null)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var document = await _dbContext.ServiceCostCalculationDocuments
            .FirstOrDefaultAsync(
                x => x.Id == stage.ServiceCostCalculationDocumentId,
                CancellationToken.None);
        if (document is not null
            && document.Status == ServiceCostCalculationStatus.InProgress)
        {
            document.Status = ServiceCostCalculationStatus.New;
            document.UpdatedAt = now;
        }

        stage.Status = ServiceCostCalculationStageStatus.Failed;
        stage.Message = null;
        stage.ErrorMessage = FormatError(exception);
        stage.FailureCount += 1;
        stage.ErrorOccurredAtUtc = now;
        stage.CompletedAtUtc = now;
        stage.LastUpdatedAtUtc = now;
        try
        {
            await _dbContext.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception logException)
        {
            _logger.LogError(
                logException,
                "Failed to persist calculation stage error for stage {StageId}",
                stageId);
        }
    }

    private static string FormatError(Exception exception)
    {
        var root = exception.GetBaseException();
        var message = string.IsNullOrWhiteSpace(root.Message)
            ? root.GetType().Name
            : $"{root.GetType().Name}: {root.Message}";
        return Truncate(message, MaxLogMessageLength);
    }

    private static string Truncate(string value, int maximumLength) =>
        value.Length <= maximumLength ? value : value[..maximumLength];
}
