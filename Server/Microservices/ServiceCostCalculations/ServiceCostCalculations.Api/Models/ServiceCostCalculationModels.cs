using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ServiceCostCalculations.Api.Models;

public sealed class UInt64StringJsonConverter : JsonConverter<ulong>
{
    public override ulong Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String
            ? ulong.Parse(reader.GetString()!, CultureInfo.InvariantCulture)
            : reader.GetUInt64();

    public override void Write(
        Utf8JsonWriter writer,
        ulong value,
        JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
}

public sealed class NullableUInt64StringJsonConverter : JsonConverter<ulong?>
{
    public override ulong? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        return reader.TokenType == JsonTokenType.String
            ? ulong.Parse(reader.GetString()!, CultureInfo.InvariantCulture)
            : reader.GetUInt64();
    }

    public override void Write(
        Utf8JsonWriter writer,
        ulong? value,
        JsonSerializerOptions options)
    {
        if (value.HasValue)
        {
            writer.WriteStringValue(value.Value.ToString(CultureInfo.InvariantCulture));
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}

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

    public ServiceCostCalculationDocumentListItemDto? Document { get; set; }
}

public class ServiceCostCalculationProcessingResultDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public int StatusId { get; set; }

    public string StatusName { get; set; } = string.Empty;
}

public sealed record DocumentNumberAllocation(string Number, int Year);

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
