namespace Economist.Messaging;

public sealed record ServiceCostCalculationRequestedEvent(
    ulong DocumentId,
    Guid CommandId,
    DateTime OccurredAtUtc);

public sealed record ServiceCostCalculationCancellationRequestedEvent(
    ulong DocumentId,
    Guid CommandId,
    DateTime OccurredAtUtc);
