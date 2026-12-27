using Confluent.Kafka;
using System.Text;
using Economist.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace Api.Messaging;

public class OutboxRelay : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxRelay> _logger;

    public OutboxRelay(
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxRelay> logger)
    {
        _configuration = configuration;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue("Kafka:Enabled", false))
        {
            return;
        }

        var bootstrapServers = _configuration["Kafka:BootstrapServers"]
            ?? throw new InvalidOperationException("Kafka:BootstrapServers is not configured.");
        using var producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true
        }).Build();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishBatchAsync(producer, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Outbox publishing cycle failed");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), stoppingToken);
        }
    }

    private async Task PublishBatchAsync(
        IProducer<string, string> producer,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EconomistDbContext>();
        var messages = await dbContext.OutboxMessages
            .Where(x => x.ProcessedAt == null)
            .OrderBy(x => x.OccurredAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                var kafkaMessage = new Message<string, string>
                {
                    Key = message.MessageKey,
                    Value = message.Payload
                };
                kafkaMessage.Headers = new Headers
                {
                    { "message-id", Encoding.UTF8.GetBytes(message.Id.ToString()) },
                    { "message-type", Encoding.UTF8.GetBytes(message.MessageType) }
                };
                var delivery = await producer.ProduceAsync(
                    message.Topic,
                    kafkaMessage,
                    cancellationToken);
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
