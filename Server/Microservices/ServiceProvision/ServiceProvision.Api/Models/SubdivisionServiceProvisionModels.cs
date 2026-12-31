using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ServiceProvision.Api.Models;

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

public class SubdivisionServiceProvisionDocumentDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public int ExecutorSubdivisionId { get; set; }

    public string ExecutorSubdivisionName { get; set; } = string.Empty;

    public int DistributionMethodId { get; set; }

    public string DistributionMethodName { get; set; } = string.Empty;

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public IReadOnlyList<SubdivisionServiceProvisionRecipientDto> Recipients { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
}

public class SubdivisionServiceProvisionRecipientDto
{
    public int Id { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;
}

public class SaveSubdivisionServiceProvisionDocumentDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Выберите подразделение-исполнителя.")]
    public int ExecutorSubdivisionId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите способ распределения.")]
    public int DistributionMethodId { get; set; }

    public DateOnly PeriodMonth { get; set; }

    [MinLength(1, ErrorMessage = "Выберите хотя бы одно подразделение-получателя.")]
    [MaxLength(100, ErrorMessage = "Нельзя выбрать более 100 подразделений-получателей.")]
    public List<int> RecipientSubdivisionIds { get; set; } = [];
}

public class SubdivisionServiceProvisionDocumentListItemDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public int ExecutorSubdivisionId { get; set; }

    public string ExecutorSubdivisionName { get; set; } = string.Empty;

    public string DistributionMethodName { get; set; } = string.Empty;

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int RecipientCount { get; set; }

    public IReadOnlyList<string> RecipientNames { get; set; } = [];
}

public class SubdivisionServiceProvisionDocumentFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

    public int? ExecutorSubdivisionId { get; set; }

    public int? DistributionMethodId { get; set; }

    public IReadOnlyList<SubdivisionServiceProvisionFormLineDto> Recipients { get; set; } = [];

    public IReadOnlyList<SubdivisionDto> Subdivisions { get; set; } = [];

    public IReadOnlyList<ServiceProvisionDistributionMethodDto> DistributionMethods { get; set; } = [];

    public IReadOnlyList<int> RecentSubdivisionIds { get; set; } = [];
}

public class ServiceProvisionDistributionMethodDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class SubdivisionServiceProvisionFormLineDto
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

public class SubdivisionServiceProvisionWorkspaceDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public IReadOnlyList<SubdivisionServiceProvisionDocumentListItemDto> Documents { get; set; } = [];
}

public sealed class ServiceProvisionMonthDistributionMethodDto
{
    public int ExecutorSubdivisionId { get; set; }

    public int DistributionMethodId { get; set; }
}
