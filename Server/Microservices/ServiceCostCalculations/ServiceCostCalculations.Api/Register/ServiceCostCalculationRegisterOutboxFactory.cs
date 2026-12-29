using System.Text.Json;
using Economist.Messaging;
using Economist.Outbox;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Register;

public static class ServiceCostCalculationRegisterOutboxFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static void AddMessage(
        ServiceCostCalculationsDbContext dbContext,
        ServiceCostCalculationDocument document,
        IReadOnlyList<RegisterDocumentLine> lines,
        bool deleted,
        DateTime occurredAtUtc)
    {
        var occurredAt = AsUtc(occurredAtUtc);
        IReadOnlyList<RegisterDocumentLine> normalizedLines = deleted
            ? []
            : lines.Select(line => line with
            {
                IncomeExpenseKindId = (int)IncomeExpenseKind.Own
            }).ToList();
        var integrationEvent = new RegisterDocumentChangedEvent(
            Guid.NewGuid(),
            DocumentType.ServiceCostCalculationDocument.ToString(),
            document.Id,
            document.DocumentNumber,
            occurredAt.Ticks,
            deleted,
            document.PeriodMonth,
            normalizedLines,
            occurredAt);
        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            MessagingTopics.IncomeExpensesRegister,
            $"service-cost-calculation:{document.Id}",
            nameof(RegisterDocumentChangedEvent),
            JsonSerializer.Serialize(integrationEvent, JsonOptions),
            occurredAt));
    }

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
