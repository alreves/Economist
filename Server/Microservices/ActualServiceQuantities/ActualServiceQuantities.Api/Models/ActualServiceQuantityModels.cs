using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ActualServiceQuantities.Api.Models;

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

public class ActualServiceQuantityDocumentDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int ProvidedServiceId { get; set; }

    public string ProvidedServiceName { get; set; } = string.Empty;

    public IReadOnlyList<ActualServiceQuantityLineDto> Lines { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
}

public class ActualServiceQuantityLineDto
{
    public int Id { get; set; }

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
}

public class SaveActualServiceQuantityDocumentDto
{
    public DateOnly PeriodMonth { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите подразделение-источник.")]
    public int SourceSubdivisionId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите услугу.")]
    public int ProvidedServiceId { get; set; }

    [MinLength(1, ErrorMessage = "Добавьте хотя бы одно подразделение-получателя.")]
    [MaxLength(100, ErrorMessage = "Нельзя добавить более 100 подразделений-получателей.")]
    public List<SaveActualServiceQuantityLineDto> Lines { get; set; } = [];
}

public class SaveActualServiceQuantityLineDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Выберите подразделение-получателя.")]
    public int RecipientSubdivisionId { get; set; }

    [Range(typeof(decimal), "0.0001", "999999999.9999", ErrorMessage = "Количество должно быть больше нуля.")]
    public decimal Quantity { get; set; }
}

public class ActualServiceQuantityDocumentListItemDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public string ProvidedServiceName { get; set; } = string.Empty;

    public int RecipientCount { get; set; }

    public decimal TotalQuantity { get; set; }
}

public class ActualServiceQuantityDocumentFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

    public int? SourceSubdivisionId { get; set; }

    public int? ProvidedServiceId { get; set; }

    public IReadOnlyList<ActualServiceQuantityFormLineDto> Lines { get; set; } = [];

    public IReadOnlyList<SubdivisionOptionDto> Subdivisions { get; set; } = [];

    public IReadOnlyList<ProvidedServiceOptionDto> Services { get; set; } = [];

    public IReadOnlyList<int> RecentSubdivisionIds { get; set; } = [];
}

public class ActualServiceQuantityFormLineDto
{
    public int? RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
}

public class SubdivisionOptionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class ProvidedServiceOptionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string FullPath { get; set; } = string.Empty;
}

public class ActualServiceQuantitiesWorkspaceDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public IReadOnlyList<ActualServiceQuantityDocumentListItemDto> Documents { get; set; } = [];

    public ProvidedServicesWorkspaceDto Services { get; set; } = new();
}

public class ActualServiceQuantityMonthTotalDto
{
    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int ProvidedServiceId { get; set; }

    public string ProvidedServiceName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
}

public sealed record DocumentNumberAllocation(string Number, int Year);
