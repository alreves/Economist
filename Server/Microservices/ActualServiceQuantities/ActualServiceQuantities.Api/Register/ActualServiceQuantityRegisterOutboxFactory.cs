using System.Text.Json;
using ActualServiceQuantities.DataAccess.Entities;
using Economist.Messaging;
using Economist.Outbox;

namespace ActualServiceQuantities.Api.Register;

public static class ActualServiceQuantityRegisterOutboxFactory
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public static OutboxMessage CreateMessage(
        ActualServiceQuantityDocument document,
        bool deleted,
        DateTime occurredAtUtc)
    {
        var occurredAt = AsUtc(occurredAtUtc);
        IReadOnlyList<ActualServiceQuantityRegisterLine> lines = deleted
            ? []
            : document.Lines.Select(line => new ActualServiceQuantityRegisterLine(
                line.RecipientSubdivisionId,
                line.RecipientSubdivisionName,
                line.Quantity)).ToList();
        var integrationEvent = new ActualServiceQuantityRegisterChangedEvent(
            Guid.NewGuid(),
            document.Id,
            document.DocumentNumber,
            occurredAt.Ticks,
            deleted,
            document.PeriodMonth,
            document.SourceSubdivisionId,
            document.SourceSubdivisionName,
            document.ProvidedServiceId,
            document.ProvidedServiceName,
            lines,
            occurredAt);
        return OutboxMessage.Create(
            MessagingTopics.ActualServiceQuantitiesRegister,
            GetMessageKey(document.Id),
            integrationEvent.GetType().Name,
            JsonSerializer.Serialize(integrationEvent, JsonOptions),
            occurredAt);
    }

    public static OutboxMessage CreateForBackfill(
        ActualServiceQuantityDocument document)
    {
        var occurredAt = document.UpdatedAt ?? document.CreatedAt;
        return CreateMessage(document, false, occurredAt);
    }

    public static string GetMessageKey(ulong documentId) =>
        $"actual-service-quantity:{documentId}";

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
