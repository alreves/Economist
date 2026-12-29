using System.Text.Json;
using Economist.Messaging;
using Economist.Outbox;
using ServiceProvision.DataAccess.Entities;

namespace ServiceProvision.Api.Register;

public static class ExpenseDistributionOutboxFactory
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public static OutboxMessage CreateMessage(
        SubdivisionServiceProvisionDocument document,
        bool deleted,
        DateTime occurredAtUtc)
    {
        var occurredAt = AsUtc(occurredAtUtc);
        IReadOnlyList<ExpenseDistributionRegisterRecipient> recipients = deleted
            ? []
            : document.Recipients.Select(recipient =>
                new ExpenseDistributionRegisterRecipient(
                    recipient.SubdivisionId,
                    recipient.SubdivisionName)).ToList();
        var integrationEvent = new ExpenseDistributionRegisterChangedEvent(
            Guid.NewGuid(),
            DocumentType.SubdivisionServiceProvisionDocument.ToString(),
            document.Id,
            document.DocumentNumber,
            occurredAt.Ticks,
            deleted,
            document.PeriodMonth,
            document.ExecutorSubdivisionId,
            document.ExecutorSubdivisionName,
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
        SubdivisionServiceProvisionDocument document) =>
        CreateMessage(document, false, document.UpdatedAt ?? document.CreatedAt);

    public static string GetMessageKey(ulong documentId) =>
        $"expense-distribution:service-provision:{documentId}";

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
