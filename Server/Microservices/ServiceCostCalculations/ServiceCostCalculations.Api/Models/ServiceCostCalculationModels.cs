using System.Text.Json.Serialization;
using Economist.Documents;

namespace ServiceCostCalculations.Api.Models;

public class ServiceCostCalculationDocumentListItemDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public string StatusName { get; set; } = string.Empty;
}

public class ServiceCostCalculationDocumentDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public int StatusId { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
}

public class SaveServiceCostCalculationDocumentDto
{
    public DateOnly PeriodMonth { get; set; }
}

public class ServiceCostCalculationDocumentFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

    public int StatusId { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public IReadOnlyList<ServiceCostCalculationExecutionStageDto> ExecutionStages { get; set; } = [];
}
public class ServiceCostCalculationsWorkspaceDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public PageInfo Pagination { get; set; } = new();

    public ServiceCostCalculationDocumentListItemDto? Document { get; set; }

    public IReadOnlyList<ServiceCostCalculationDocumentListItemDto> Documents { get; set; } = [];
}

public class ServiceCostCalculationProcessingResultDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public int StatusId { get; set; }

    public string StatusName { get; set; } = string.Empty;
}

public sealed class ServiceCostCalculationActivityDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public DateOnly PeriodMonth { get; set; }

    public int StatusId { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public DateTime LastActivityAtUtc { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public string? ErrorMessage { get; set; }

    public bool CanRetry { get; set; }
}

public sealed class ServiceCostCalculationExecutionStageDto
{
    public long Id { get; set; }

    public string CommandId { get; set; } = string.Empty;

    public string StageCode { get; set; } = string.Empty;

    public string StageName { get; set; } = string.Empty;

    public int StatusId { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public string? Message { get; set; }

    public string? ErrorMessage { get; set; }

    public int Attempts { get; set; }

    public int FailureCount { get; set; }

    public DateTime StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime? ErrorOccurredAtUtc { get; set; }

    public DateTime LastUpdatedAtUtc { get; set; }
}
