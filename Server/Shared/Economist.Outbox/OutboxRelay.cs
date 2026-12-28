using System.Text;
using Confluent.Kafka;
using KafkaFlow;
using KafkaFlow.Producers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Economist.Outbox;

public sealed class OutboxRelay<TDbContext> : BackgroundService
    where TDbContext : DbContext, IOutboxDbContext
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    private readonly IProducerAccessor _producerAccessor;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxRelay<TDbContext>> _logger;
    private readonly string _producerName;

    public OutboxRelay(
        IProducerAccessor producerAccessor,
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxRelay<TDbContext>> logger,
        string producerName)
    {
        _producerAccessor = producerAccessor;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _producerName = producerName;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var producer = _producerAccessor.GetProducer(_producerName);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishBatchAsync(producer, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Outbox publishing cycle failed for {DbContext}",
                    typeof(TDbContext).Name);
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task PublishBatchAsync(
        IMessageProducer producer,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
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
                _logger.LogWarning(
                    ex,
                    "Failed to publish outbox message {MessageId}",
                    message.Id);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
