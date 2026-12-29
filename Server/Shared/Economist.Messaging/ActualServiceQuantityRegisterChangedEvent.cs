namespace Economist.Messaging;

public sealed record ActualServiceQuantityRegisterChangedEvent(
    Guid EventId,
    ulong DocumentId,
    string DocumentNumber,
    long Version,
    bool Deleted,
    DateOnly PeriodMonth,
    int SourceSubdivisionId,
    string SourceSubdivisionName,
    int ProvidedServiceId,
    string ProvidedServiceName,
    IReadOnlyList<ActualServiceQuantityRegisterLine> Lines,
    DateTime OccurredAtUtc);

public sealed record ActualServiceQuantityRegisterLine(
    int RecipientSubdivisionId,
    string RecipientSubdivisionName,
    decimal Quantity);
