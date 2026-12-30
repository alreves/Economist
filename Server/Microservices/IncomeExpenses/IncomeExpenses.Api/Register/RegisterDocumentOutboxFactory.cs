using System.Text.Json;
using Economist.Messaging;
using IncomeExpenses.DataAccess.Entities;

namespace IncomeExpenses.Api.Register;

public static class RegisterDocumentOutboxFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static OutboxMessage CreateForMutation(
        IncomeExpensesInput input,
        bool deleted,
        DateTime occurredAtUtc)
    {
        var occurredAt = AsUtc(occurredAtUtc);
        IReadOnlyList<RegisterDocumentLine> lines = deleted
            ? []
            : input.Lines.Select(line => new RegisterDocumentLine(
                input.SubdivisionId,
                input.SubdivisionName,
                line.ArticleId,
                line.ArticleName,
                (int)input.TypeId,
                line.Amount,
                (int)IncomeExpenseKind.Own,
                input.SubdivisionId,
                input.SubdivisionName)).ToList();
        var integrationEvent = new RegisterDocumentChangedEvent(
            Guid.NewGuid(),
            DocumentType.IncomeExpensesInput.ToString(),
            input.Id,
            input.DocumentNumber,
            occurredAt.Ticks,
            deleted,
            input.OperationDate,
            lines,
            occurredAt);
        return OutboxMessage.Create(
            MessagingTopics.IncomeExpensesRegister,
            $"income-expenses-input:{input.Id}",
            integrationEvent.GetType().Name,
            JsonSerializer.Serialize(integrationEvent, JsonOptions),
            occurredAt);
    }

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
