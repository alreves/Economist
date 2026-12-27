using System.Text.Json.Serialization;

namespace Economist.Data.Models;

public class SubdivisionTaskPerformanceDocumentListItemDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public int ExecutorSubdivisionId { get; set; }

    public string ExecutorSubdivisionName { get; set; } = string.Empty;

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int RecipientCount { get; set; }

    public IReadOnlyList<string> RecipientNames { get; set; } = [];

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }
}

public class SubdivisionTaskPerformanceDocumentFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public int? ExecutorSubdivisionId { get; set; }

    public IReadOnlyList<SubdivisionTaskPerformanceFormLineDto> Recipients { get; set; } = [];

    public IReadOnlyList<SubdivisionDto> Subdivisions { get; set; } = [];

    public IReadOnlyList<int> RecentSubdivisionIds { get; set; } = [];
}

public class SubdivisionTaskPerformanceFormLineDto
{
    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;
}
