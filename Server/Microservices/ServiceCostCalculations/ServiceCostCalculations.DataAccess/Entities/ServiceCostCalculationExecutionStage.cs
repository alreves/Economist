namespace ServiceCostCalculations.DataAccess.Entities;

public class ServiceCostCalculationExecutionStage
{
    public long Id { get; set; }

    public ulong ServiceCostCalculationDocumentId { get; set; }

    public ServiceCostCalculationDocument Document { get; set; } = null!;

    public Guid CommandId { get; set; }

    public string StageCode { get; set; } = string.Empty;

    public string StageName { get; set; } = string.Empty;

    public ServiceCostCalculationStageStatus Status { get; set; }

    public string? Message { get; set; }

    public string? ErrorMessage { get; set; }

    public int Attempts { get; set; } = 1;

    public int FailureCount { get; set; }

    public DateTime StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime? ErrorOccurredAtUtc { get; set; }

    public DateTime LastUpdatedAtUtc { get; set; }
}
