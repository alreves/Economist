namespace Economist.Messaging;

public sealed record ExpenseDistributionRegisterChangedEvent(
    Guid EventId,
    string SourceDocumentType,
    ulong SourceDocumentId,
    string SourceDocumentNumber,
    long Version,
    bool Deleted,
    DateOnly PeriodMonth,
    int SourceSubdivisionId,
    string SourceSubdivisionName,
    IReadOnlyList<ExpenseDistributionRegisterRecipient> Recipients,
    DateTime OccurredAtUtc);

public sealed record ExpenseDistributionRegisterRecipient(
    int RecipientSubdivisionId,
    string RecipientSubdivisionName);
