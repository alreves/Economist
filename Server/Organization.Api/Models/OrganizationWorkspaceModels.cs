using System.Text.Json.Serialization;

namespace Organization.Api.Models;

public class SubdivisionCharacteristicDocumentFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public DateOnly EffectiveDate { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

    public IReadOnlyList<SubdivisionCharacteristicDocumentFormLineDto> Lines { get; set; } = [];

    public IReadOnlyList<SubdivisionCharacteristicDocumentFormOptionDto> Subdivisions { get; set; } = [];

    public IReadOnlyList<SubdivisionCharacteristicDocumentFormOptionDto> Characteristics { get; set; } = [];
}

public class SubdivisionCharacteristicDocumentFormLineDto
{
    public int? Id { get; set; }

    public int? SubdivisionId { get; set; }

    public string? SubdivisionName { get; set; }

    public int? CharacteristicId { get; set; }

    public string? CharacteristicName { get; set; }

    public string? Unit { get; set; }

    public decimal? Value { get; set; }
}

public class SubdivisionCharacteristicDocumentFormOptionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Unit { get; set; }
}
