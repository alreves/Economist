using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Register;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationProcessor : IServiceCostCalculationProcessor
{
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

        if (document.Status != ServiceCostCalculationStatus.InProgress)
        {
            document.Status = ServiceCostCalculationStatus.InProgress;
            document.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await _hierarchyBuilder.BuildAsync(document, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        var lines = await _calculator.CalculateAsync(
            document.Id,
            document.PeriodMonth,
            cancellationToken);
        var now = DateTime.UtcNow;
        ServiceCostCalculationRegisterOutboxFactory.AddMessage(
            _dbContext,
            document,
            lines,
            false,
            now);

        document.Status = ServiceCostCalculationStatus.Processed;
        document.UpdatedAt = now;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
