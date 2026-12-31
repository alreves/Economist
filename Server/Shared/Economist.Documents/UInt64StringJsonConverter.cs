using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Economist.Documents;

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
