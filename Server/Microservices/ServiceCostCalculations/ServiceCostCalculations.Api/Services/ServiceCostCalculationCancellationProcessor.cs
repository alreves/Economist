using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Register;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationCancellationProcessor
    : IServiceCostCalculationCancellationProcessor
{
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly ILogger<ServiceCostCalculationCancellationProcessor> _logger;

    public ServiceCostCalculationCancellationProcessor(
        ServiceCostCalculationsDbContext dbContext,
        ILogger<ServiceCostCalculationCancellationProcessor> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task CancelAsync(
        ServiceCostCalculationCancellationRequestedEvent message,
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

        if (document.Status == ServiceCostCalculationStatus.New)
        {
            _logger.LogInformation(
                "Skipping duplicate cancellation command {CommandId} for document {DocumentId}",
                message.CommandId,
                message.DocumentId);
            return;
        }

        var now = DateTime.UtcNow;
        var hierarchyEntries = await _dbContext
            .ExpenseDistributionHierarchyRegisterEntries
            .Where(x => x.ServiceCostCalculationDocumentId == document.Id)
            .ToListAsync(cancellationToken);
        _dbContext.ExpenseDistributionHierarchyRegisterEntries.RemoveRange(
            hierarchyEntries);
        ServiceCostCalculationRegisterOutboxFactory.AddMessage(
            _dbContext,
            document,
            [],
            true,
            now);
        document.Status = ServiceCostCalculationStatus.New;
        document.UpdatedAt = now;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
