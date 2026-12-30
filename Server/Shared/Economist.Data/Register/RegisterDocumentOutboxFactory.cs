using System.Text.Json;
using Economist.DataAccess.Entities;
using Economist.Messaging;

namespace Economist.Data.Register;

public static class RegisterDocumentOutboxFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static OutboxMessage CreateForMutation(
        IncomeExpensesInput input,
        bool deleted,
        DateTime occurredAtUtc)
    {
        var occurredAt = AsUtc(occurredAtUtc);
        return BuildInputMessage(input, deleted, occurredAt.Ticks, occurredAt);
    }

    public static OutboxMessage CreateForMutation(
        ConditionallyFixedExpenseDocument document,
        bool deleted,
        DateTime occurredAtUtc)
    {
        var occurredAt = AsUtc(occurredAtUtc);
        return BuildFixedExpenseMessage(document, deleted, occurredAt.Ticks, occurredAt);
    }

    public static OutboxMessage CreateForBackfill(IncomeExpensesInput input)
    {
        var occurredAt = AsUtc(input.UpdatedAt ?? input.CreatedAt);
        return BuildInputMessage(input, false, occurredAt.Ticks, occurredAt);
    }

    public static OutboxMessage CreateForBackfill(ConditionallyFixedExpenseDocument document)
    {
        var occurredAt = AsUtc(document.UpdatedAt ?? document.CreatedAt);
        return BuildFixedExpenseMessage(document, false, occurredAt.Ticks, occurredAt);
    }

    public static string GetMessageKey(IncomeExpensesInput input) =>
        $"income-expenses-input:{input.Id}";

    public static string GetMessageKey(ConditionallyFixedExpenseDocument document) =>
        $"conditionally-fixed-expense:{document.Id}";

    private static OutboxMessage BuildInputMessage(
        IncomeExpensesInput input,
        bool deleted,
        long version,
        DateTime occurredAtUtc)
    {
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
            version,
            deleted,
            input.OperationDate,
            lines,
            occurredAtUtc);
        return CreateOutboxMessage(
            GetMessageKey(input),
            integrationEvent,
            occurredAtUtc);
    }

    private static OutboxMessage BuildFixedExpenseMessage(
        ConditionallyFixedExpenseDocument document,
        bool deleted,
        long version,
        DateTime occurredAtUtc)
    {
        IReadOnlyList<RegisterDocumentLine> lines = deleted
            ? []
            : document.Allocations.Select(allocation => new RegisterDocumentLine(
                allocation.SubdivisionId,
                allocation.SubdivisionName,
                document.ArticleId,
                document.Article.Name,
                (int)IncomeExpensesTypes.Expenses,
                allocation.Amount,
                (int)IncomeExpenseKind.Own,
                allocation.SubdivisionId,
                allocation.SubdivisionName)).ToList();
        var integrationEvent = new RegisterDocumentChangedEvent(
            Guid.NewGuid(),
            DocumentType.ConditionallyFixedExpense.ToString(),
            document.Id,
            document.DocumentNumber,
            version,
            deleted,
            document.OperationDate,
            lines,
            occurredAtUtc);
        return CreateOutboxMessage(
            GetMessageKey(document),
            integrationEvent,
            occurredAtUtc);
    }

    private static OutboxMessage CreateOutboxMessage(
        string messageKey,
        RegisterDocumentChangedEvent integrationEvent,
        DateTime occurredAtUtc) =>
        OutboxMessage.Create(
            MessagingTopics.IncomeExpensesRegister,
            messageKey,
            integrationEvent.GetType().Name,
            JsonSerializer.Serialize(integrationEvent, JsonOptions),
            occurredAtUtc);

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
