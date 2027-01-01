using System.Diagnostics;
using KafkaFlow;
using Microsoft.Extensions.Logging;

namespace Economist.Messaging;

public sealed class EconomistKafkaActivityMiddleware : IMessageMiddleware
{
    private readonly ILogger<EconomistKafkaActivityMiddleware> _logger;

    public EconomistKafkaActivityMiddleware(
        ILogger<EconomistKafkaActivityMiddleware> logger)
    {
        _logger = logger;
    }

    public async Task Invoke(IMessageContext context, MiddlewareDelegate next)
    {
        var topic = context.ConsumerContext.Topic;
        var consumerGroup = context.ConsumerContext.GroupId;
        var traceParent = KafkaTelemetry.ReadHeader(
            context,
            CorrelationContext.TraceParentHeaderName);
        var correlationId = CorrelationContext.NormalizeOrCreate(
            KafkaTelemetry.ReadHeader(context, CorrelationContext.KafkaHeaderName));
        var parentContext = default(ActivityContext);
        if (!string.IsNullOrWhiteSpace(traceParent))
        {
            ActivityContext.TryParse(traceParent, null, out parentContext);
        }

        var tags = new ActivityTagsCollection
        {
            { "messaging.system", "kafka" },
            { "messaging.operation.type", "process" },
            { "messaging.destination.name", topic },
            { "messaging.consumer.group.name", consumerGroup },
            { "messaging.kafka.message.offset", context.ConsumerContext.Offset },
            { "messaging.kafka.message.partition", context.ConsumerContext.Partition },
            { CorrelationContext.ActivityTagName, correlationId }
        };
        using var activity = KafkaTelemetry.ActivitySource.StartActivity(
            $"process {topic}",
            ActivityKind.Consumer,
            parentContext,
            tags);
        CorrelationContext.SetCurrent(correlationId);
        activity?.SetBaggage(CorrelationContext.BaggageKey, correlationId);

        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId,
            ["KafkaTopic"] = topic,
            ["KafkaConsumerGroup"] = consumerGroup,
            ["KafkaPartition"] = context.ConsumerContext.Partition,
            ["KafkaOffset"] = context.ConsumerContext.Offset
        });
        var startedAt = Stopwatch.GetTimestamp();
        var messageAge = KafkaTelemetry.TryGetMessageAgeMilliseconds(context.Message.Value);
        try
        {
            await next(context);
            KafkaTelemetry.RecordProcessing(
                topic,
                consumerGroup,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
                succeeded: true,
                messageAge);
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception exception)
        {
            KafkaTelemetry.RecordProcessing(
                topic,
                consumerGroup,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
                succeeded: false,
                messageAge);
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            activity?.AddException(exception);
            throw;
        }
    }
}
