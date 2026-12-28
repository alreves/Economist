namespace Organization.Api.Models;

using System.Text.Json.Serialization;

public class SubdivisionCharacteristicRegisterEntryDto
{
    public int Id { get; set; }

    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong DocumentId { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentLineId { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public int CharacteristicId { get; set; }

    public string CharacteristicName { get; set; } = string.Empty;

    public string? Unit { get; set; }

    public DateOnly EffectiveDate { get; set; }

    public decimal Value { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
