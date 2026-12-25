namespace Economist.Data.Models;

public class SubdivisionCharacteristicRegisterEntryDto
{
    public int Id { get; set; }

    public int DocumentId { get; set; }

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
