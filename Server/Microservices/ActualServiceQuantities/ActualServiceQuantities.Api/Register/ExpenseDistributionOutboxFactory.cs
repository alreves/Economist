using System.Text.Json;
using ActualServiceQuantities.DataAccess.Entities;
using Economist.Messaging;
using Economist.Outbox;

namespace ActualServiceQuantities.Api.Register;

public static class ExpenseDistributionOutboxFactory
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public static OutboxMessage CreateMessage(
        ActualServiceQuantityDocument document,
        bool deleted,
        DateTime occurredAtUtc)
    {
        var occurredAt = AsUtc(occurredAtUtc);
        IReadOnlyList<ExpenseDistributionRegisterRecipient> recipients = deleted
            ? []
            : document.Lines.Select(line =>
                new ExpenseDistributionRegisterRecipient(
                    line.RecipientSubdivisionId,
                    line.RecipientSubdivisionName)).ToList();
        var integrationEvent = new ExpenseDistributionRegisterChangedEvent(
            Guid.NewGuid(),
            DocumentType.ActualServiceQuantityDocument.ToString(),
            document.Id,
            document.DocumentNumber,
            occurredAt.Ticks,
            deleted,
            document.PeriodMonth,
            document.SourceSubdivisionId,
            document.SourceSubdivisionName,
            recipients,
            occurredAt);
        return OutboxMessage.Create(
            MessagingTopics.ExpenseDistributionRegister,
            GetMessageKey(document.Id),
            nameof(ExpenseDistributionRegisterChangedEvent),
            JsonSerializer.Serialize(integrationEvent, JsonOptions),
            occurredAt);
    }

    public static OutboxMessage CreateForBackfill(
        ActualServiceQuantityDocument document) =>
        CreateMessage(document, false, document.UpdatedAt ?? document.CreatedAt);

    public static string GetMessageKey(ulong documentId) =>
        $"expense-distribution:actual-service-quantity:{documentId}";

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
