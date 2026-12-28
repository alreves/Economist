using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationProcessor : IServiceCostCalculationProcessor
{
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly ILogger<ServiceCostCalculationProcessor> _logger;

    public ServiceCostCalculationProcessor(
        ServiceCostCalculationsDbContext dbContext,
        ILogger<ServiceCostCalculationProcessor> logger)
    {
        _dbContext = dbContext;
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

        if (document.Status != ServiceCostCalculationStatus.InProgress)
        {
            document.Status = ServiceCostCalculationStatus.InProgress;
            document.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await ProcessCoreAsync(message, cancellationToken);

        document.Status = ServiceCostCalculationStatus.Processed;
        document.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Task ProcessCoreAsync(
        ServiceCostCalculationRequestedEvent message,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // TODO: implement the approved service cost calculation methodology.
        return Task.CompletedTask;
    }
}
