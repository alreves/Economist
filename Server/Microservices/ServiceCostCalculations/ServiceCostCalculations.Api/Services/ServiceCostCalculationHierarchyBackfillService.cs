using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationHierarchyBackfillService : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ServiceCostCalculationHierarchyBackfillService> _logger;

    public ServiceCostCalculationHierarchyBackfillService(
        IServiceScopeFactory scopeFactory,
        ILogger<ServiceCostCalculationHierarchyBackfillService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(RetryDelay, stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<ServiceCostCalculationsDbContext>();
                var builder = scope.ServiceProvider
                    .GetRequiredService<IServiceCostCalculationHierarchyBuilder>();
                var documents = await dbContext.ServiceCostCalculationDocuments
                    .Where(x => x.Status == ServiceCostCalculationStatus.Processed
                        && !dbContext.ExpenseDistributionHierarchyRegisterEntries.Any(
                            entry => entry.ServiceCostCalculationDocumentId == x.Id))
                    .OrderBy(x => x.PeriodMonth)
                    .ToListAsync(stoppingToken);
                if (documents.Count == 0)
                {
                    return;
                }

                foreach (var document in documents)
                {
                    await builder.BuildAsync(document, stoppingToken);
                }

                await dbContext.SaveChangesAsync(stoppingToken);
                _logger.LogInformation(
                    "Backfilled expense distribution hierarchy for {DocumentCount} processed service cost calculation documents",
                    documents.Count);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Service cost calculation hierarchy backfill failed; retrying");
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }

        stoppingToken.ThrowIfCancellationRequested();
    }
}
