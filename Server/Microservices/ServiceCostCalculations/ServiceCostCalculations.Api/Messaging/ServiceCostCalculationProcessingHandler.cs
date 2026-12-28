using Economist.Messaging;
using KafkaFlow;
using ServiceCostCalculations.Api.Services;

namespace ServiceCostCalculations.Api.Messaging;

public sealed class ServiceCostCalculationProcessingHandler
    : IMessageHandler<ServiceCostCalculationRequestedEvent>
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ServiceCostCalculationProcessingHandler> _logger;

    public ServiceCostCalculationProcessingHandler(
        IServiceScopeFactory scopeFactory,
        ILogger<ServiceCostCalculationProcessingHandler> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task Handle(
        IMessageContext context,
        ServiceCostCalculationRequestedEvent message)
    {
        var cancellationToken = context.ConsumerContext.WorkerStopped;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider
                    .GetRequiredService<IServiceCostCalculationProcessor>();
                await processor.ProcessAsync(message, cancellationToken);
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
                    "Service cost calculation failed for document {DocumentId} and command {CommandId}; retrying",
                    message.DocumentId,
                    message.CommandId);
            }

            await Task.Delay(RetryDelay, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }
}
