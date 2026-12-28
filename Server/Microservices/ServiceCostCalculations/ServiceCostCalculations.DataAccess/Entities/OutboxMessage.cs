namespace ServiceCostCalculations.DataAccess.Entities;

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
            Payload = payload,
            OccurredAt = occurredAt
        };
}
