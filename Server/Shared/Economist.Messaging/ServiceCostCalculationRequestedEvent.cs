namespace Economist.Messaging;

public sealed record ServiceCostCalculationRequestedEvent(
    ulong DocumentId,
    Guid CommandId,
    DateTime OccurredAtUtc);
