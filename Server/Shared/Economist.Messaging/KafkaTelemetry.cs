using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using KafkaFlow;

namespace Economist.Messaging;

public static class KafkaTelemetry
{
    public const string ActivitySourceName = "Economist.Kafka";
    public const string MeterName = "Economist.Kafka";
    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);

    private static readonly Meter Meter = new(MeterName);
    private static readonly Counter<long> ProcessedCounter = Meter.CreateCounter<long>(
        "economist.kafka.messages.processed",
        unit: "{message}",
        description: "Kafka messages processed successfully.");
    private static readonly Counter<long> FailedCounter = Meter.CreateCounter<long>(
        "economist.kafka.messages.failed",
        unit: "{message}",
        description: "Kafka message processing attempts that failed.");
    private static readonly Counter<long> DeadLetterCounter = Meter.CreateCounter<long>(
        "economist.kafka.messages.dead_lettered",
        unit: "{message}",
        description: "Kafka messages moved to a dead-letter topic.");
    private static readonly Histogram<double> ProcessingDuration = Meter.CreateHistogram<double>(
        "economist.kafka.processing.duration",
        unit: "ms",
        description: "Time spent processing a Kafka delivery attempt.");
    private static readonly Histogram<double> MessageAge = Meter.CreateHistogram<double>(
        "economist.kafka.message.age",
        unit: "ms",
        description: "Age of a Kafka message when processing started.");

    public static void RecordProcessing(
        string topic,
        string consumerGroup,
        double durationMilliseconds,
        bool succeeded,
        double? ageMilliseconds = null)
    {
        var tags = new TagList
        {
            { "messaging.system", "kafka" },
            { "messaging.destination.name", topic },
            { "messaging.consumer.group.name", consumerGroup },
            { "outcome", succeeded ? "success" : "failure" }
        };
        if (succeeded)
        {
            ProcessedCounter.Add(1, tags);
        }
        else
        {
            FailedCounter.Add(1, tags);
        }

        ProcessingDuration.Record(durationMilliseconds, tags);
        if (ageMilliseconds is >= 0)
        {
            MessageAge.Record(
                ageMilliseconds.Value,
                new TagList
                {
                    { "messaging.system", "kafka" },
                    { "messaging.destination.name", topic },
                    { "messaging.consumer.group.name", consumerGroup }
                });
        }
    }

    public static void RecordDeadLetter(string sourceTopic, string deadLetterTopic)
    {
        DeadLetterCounter.Add(
            1,
            new KeyValuePair<string, object?>("messaging.system", "kafka"),
            new KeyValuePair<string, object?>("messaging.destination.name", deadLetterTopic),
            new KeyValuePair<string, object?>("economist.source_topic", sourceTopic));
    }

    public static double? TryGetMessageAgeMilliseconds(object? payload)
    {
        try
        {
            var bytes = payload switch
            {
                byte[] value => value,
                ReadOnlyMemory<byte> memory => memory.ToArray(),
                string text => Encoding.UTF8.GetBytes(text),
                _ => null
            };
            if (bytes is null || bytes.Length == 0)
            {
                return null;
            }

            using var document = JsonDocument.Parse(bytes);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Name.Equals("occurredAtUtc", StringComparison.OrdinalIgnoreCase)
                    || property.Name.Equals("requestedAtUtc", StringComparison.OrdinalIgnoreCase)
                    || property.Name.Equals("createdAtUtc", StringComparison.OrdinalIgnoreCase))
                {
                    if (property.Value.TryGetDateTimeOffset(out var occurredAt))
                    {
                        return Math.Max(0, (DateTimeOffset.UtcNow - occurredAt).TotalMilliseconds);
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Malformed payloads are measured by the middleware and handled separately.
        }

        return null;
    }

    public static string? ReadHeader(IMessageContext context, string name)
    {
        foreach (var header in context.Headers)
        {
            if (!header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var value = (object?)header.Value;
            return value switch
            {
                byte[] bytes => Encoding.UTF8.GetString(bytes),
                ReadOnlyMemory<byte> memory => Encoding.UTF8.GetString(memory.Span),
                string text => text,
                null => null,
                _ => Convert.ToString(value, CultureInfo.InvariantCulture)
            };
        }

        return null;
    }
}
