using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FixedExpenses.Api.Models;

public class ConditionallyFixedExpenseWorkspaceDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto> Documents { get; set; } = [];
}

public class ConditionallyFixedExpenseDocumentFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public DateOnly OperationDate { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

    public int? ArticleId { get; set; }

    public int? CharacteristicId { get; set; }

    public decimal? TotalAmount { get; set; }

    public IReadOnlyList<ConditionallyFixedExpenseFormLineDto> Lines { get; set; } = [];

    public IReadOnlyList<ConditionallyFixedExpenseFormOptionDto> Articles { get; set; } = [];

    public IReadOnlyList<ConditionallyFixedExpenseFormOptionDto> Characteristics { get; set; } = [];

    public IReadOnlyList<ConditionallyFixedExpenseFormOptionDto> Subdivisions { get; set; } = [];
}

public class ConditionallyFixedExpenseFormLineDto
{
    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;
}

public class ConditionallyFixedExpenseFormOptionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Unit { get; set; }
}

public sealed class NullableUInt64StringJsonConverter : JsonConverter<ulong?>
{
    public override ulong? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.Null => null,
            JsonTokenType.String => ulong.Parse(reader.GetString()!, CultureInfo.InvariantCulture),
            _ => reader.GetUInt64()
        };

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
