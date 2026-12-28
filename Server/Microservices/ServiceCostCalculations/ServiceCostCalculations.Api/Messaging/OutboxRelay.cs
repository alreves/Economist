using System.Text;
using Confluent.Kafka;
using KafkaFlow;
using KafkaFlow.Producers;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.DataAccess;

namespace ServiceCostCalculations.Api.Messaging;

public sealed class OutboxRelay : BackgroundService
{
    private readonly IProducerAccessor _producerAccessor;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxRelay> _logger;

    public OutboxRelay(
        IProducerAccessor producerAccessor,
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxRelay> logger)
    {
        _producerAccessor = producerAccessor;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var producer = _producerAccessor.GetProducer(
            KafkaFlowRegistration.CommandProducerName);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishBatchAsync(producer, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Service cost calculation outbox publishing cycle failed");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), stoppingToken);
        }
    }

    private async Task PublishBatchAsync(
        IMessageProducer producer,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ServiceCostCalculationsDbContext>();
        var messages = await dbContext.OutboxMessages
            .Where(x => x.ProcessedAt == null)
            .OrderBy(x => x.OccurredAt)
            .Take(100)
            .ToListAsync(cancellationToken);
        foreach (var message in messages)
        {
            try
            {
                var headers = new MessageHeaders();
                headers.SetString("message-id", message.Id.ToString());
                headers.SetString("message-type", message.MessageType);
                var delivery = await producer.ProduceAsync(
                    message.Topic,
                    message.MessageKey,
                    Encoding.UTF8.GetBytes(message.Payload),
                    headers);
                if (delivery.Status != PersistenceStatus.Persisted)
                {
                    throw new InvalidOperationException(
                        $"Kafka did not persist outbox message {message.Id}.");
                }

                message.ProcessedAt = DateTime.UtcNow;
                message.LastError = null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.Attempts += 1;
                message.LastError = ex.Message.Length > 4000
                    ? ex.Message[..4000]
                    : ex.Message;
                _logger.LogWarning(ex, "Failed to publish outbox message {MessageId}", message.Id);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
