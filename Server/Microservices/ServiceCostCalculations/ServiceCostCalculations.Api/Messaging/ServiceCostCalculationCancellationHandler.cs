using Economist.Messaging;
using KafkaFlow;
using ServiceCostCalculations.Api.Services;

namespace ServiceCostCalculations.Api.Messaging;

public sealed class ServiceCostCalculationCancellationHandler
    : IMessageHandler<ServiceCostCalculationCancellationRequestedEvent>
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ServiceCostCalculationCancellationHandler> _logger;

    public ServiceCostCalculationCancellationHandler(
        IServiceScopeFactory scopeFactory,
        ILogger<ServiceCostCalculationCancellationHandler> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task Handle(
        IMessageContext context,
        ServiceCostCalculationCancellationRequestedEvent message)
    {
        var cancellationToken = context.ConsumerContext.WorkerStopped;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider
                    .GetRequiredService<IServiceCostCalculationCancellationProcessor>();
                await processor.CancelAsync(message, cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Service cost calculation cancellation failed for document {DocumentId} and command {CommandId}; retrying",
                    message.DocumentId,
                    message.CommandId);
            }

            await Task.Delay(RetryDelay, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }
}
