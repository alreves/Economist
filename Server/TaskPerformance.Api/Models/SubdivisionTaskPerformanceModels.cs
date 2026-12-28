using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaskPerformance.Api.Models;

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

public class SubdivisionTaskPerformanceDocumentDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public int ExecutorSubdivisionId { get; set; }

    public string ExecutorSubdivisionName { get; set; } = string.Empty;

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public IReadOnlyList<SubdivisionTaskPerformanceRecipientDto> Recipients { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
}

public class SubdivisionTaskPerformanceRecipientDto
{
    public int Id { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;
}

public class SaveSubdivisionTaskPerformanceDocumentDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Выберите подразделение-исполнителя.")]
    public int ExecutorSubdivisionId { get; set; }

    public DateOnly PeriodMonth { get; set; }

    [MinLength(1, ErrorMessage = "Выберите хотя бы одно подразделение-получателя.")]
    [MaxLength(100, ErrorMessage = "Нельзя выбрать более 100 подразделений-получателей.")]
    public List<int> RecipientSubdivisionIds { get; set; } = [];
}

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
}

public class SubdivisionTaskPerformanceDocumentFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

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

public class SubdivisionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsFolder { get; set; }
}

public class SubdivisionTaskPerformanceWorkspaceDto
{
    public IReadOnlyList<SubdivisionTaskPerformanceDocumentListItemDto> Documents { get; set; } = [];
}
