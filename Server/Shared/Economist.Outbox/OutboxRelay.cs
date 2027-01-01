using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Economist.Messaging;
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
        var pendingQuery = dbContext.OutboxMessages
            .Where(x => x.ProcessedAt == null);
        OutboxMetrics.RecordPending(await pendingQuery.CountAsync(cancellationToken));
        var messages = await pendingQuery
            .OrderBy(x => x.OccurredAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            var startedAt = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                var headers = new MessageHeaders();
                headers.SetString("message-id", message.Id.ToString());
                headers.SetString("message-type", message.MessageType);
                AddTelemetryHeaders(headers, message.Payload);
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
                OutboxMetrics.RecordPublish(
                    System.Diagnostics.Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
                    succeeded: true,
                    message.Topic);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                OutboxMetrics.RecordPublish(
                    System.Diagnostics.Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
                    succeeded: false,
                    message.Topic);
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

    private static void AddTelemetryHeaders(MessageHeaders headers, string payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            if (document.RootElement.TryGetProperty(
                    CorrelationContext.OutboxPayloadProperty,
                    out var correlationProperty)
                && correlationProperty.ValueKind == JsonValueKind.String
                && correlationProperty.GetString() is { Length: > 0 } correlationId)
            {
                headers.SetString(CorrelationContext.KafkaHeaderName, correlationId);
            }

            if (document.RootElement.TryGetProperty(
                    CorrelationContext.OutboxTraceParentProperty,
                    out var traceParentProperty)
                && traceParentProperty.ValueKind == JsonValueKind.String
                && traceParentProperty.GetString() is { Length: > 0 } traceParent)
            {
                headers.SetString(CorrelationContext.TraceParentHeaderName, traceParent);
            }
        }
        catch (JsonException)
        {
            // The payload serializer reports malformed messages when they are handled.
        }
    }
}
