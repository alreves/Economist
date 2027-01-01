using System.Text.Json;
using System.Text.Json.Nodes;
using Economist.Messaging;

namespace Economist.Outbox;

public class OutboxMessage
{
    public Guid Id { get; set; }

    public string Topic { get; set; } = string.Empty;

    public string MessageKey { get; set; } = string.Empty;

    public string MessageType { get; set; } = string.Empty;

    public string Payload { get; set; } = "{}";

    public DateTime OccurredAt { get; set; }

    public DateTime? ProcessedAt { get; set; }

    public int Attempts { get; set; }

    public string? LastError { get; set; }

    public static OutboxMessage Create(
        string topic,
        string messageKey,
        string messageType,
        string payload,
        DateTime occurredAt) => new()
        {
            Id = Guid.NewGuid(),
            Topic = topic,
            MessageKey = messageKey,
            MessageType = messageType,
            Payload = AddTelemetryContext(payload),
            OccurredAt = occurredAt
        };

    private static string AddTelemetryContext(string payload)
    {
        try
        {
            if (JsonNode.Parse(payload) is not JsonObject json)
            {
                return payload;
            }

            json[CorrelationContext.OutboxPayloadProperty] =
                CorrelationContext.CurrentCorrelationId
                ?? CorrelationContext.NormalizeOrCreate(null);
            var traceParent = CorrelationContext.CurrentTraceParent;
            if (!string.IsNullOrWhiteSpace(traceParent))
            {
                json[CorrelationContext.OutboxTraceParentProperty] = traceParent;
            }

            return json.ToJsonString();
        }
        catch (JsonException)
        {
            return payload;
        }
    }
}
