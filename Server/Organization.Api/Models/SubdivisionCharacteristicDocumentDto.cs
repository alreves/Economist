using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Organization.Api.Models;

public class SubdivisionCharacteristicDocumentDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public DateOnly EffectiveDate { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public IReadOnlyList<SubdivisionCharacteristicDocumentLineDto> Lines { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
}

public class SubdivisionCharacteristicDocumentListItemDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public DateOnly EffectiveDate { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }
}

public class SubdivisionCharacteristicDocumentLineDto
{
    public int Id { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public int CharacteristicId { get; set; }

    public string CharacteristicName { get; set; } = string.Empty;

    public string? Unit { get; set; }

    public decimal Value { get; set; }
}

public class SaveSubdivisionCharacteristicDocumentDto
{
    public DateOnly EffectiveDate { get; set; }

    [MinLength(1, ErrorMessage = "Добавьте хотя бы одну строку.")]
    [MaxLength(100, ErrorMessage = "В одном документе может быть не более 100 строк.")]
    public List<SaveSubdivisionCharacteristicDocumentLineDto> Lines { get; set; } = [];
}

public class SaveSubdivisionCharacteristicDocumentLineDto
{
    public int? Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите подразделение.")]
    public int SubdivisionId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите характеристику.")]
    public int CharacteristicId { get; set; }

    public decimal Value { get; set; }
}
