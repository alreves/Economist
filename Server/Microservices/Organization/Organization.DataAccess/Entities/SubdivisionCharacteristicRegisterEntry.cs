namespace Organization.DataAccess.Entities;

public class SubdivisionCharacteristicRegisterEntry
{
    public int Id { get; set; }

    public int DocumentLineId { get; set; }

    public SubdivisionCharacteristicDocumentLine DocumentLine { get; set; } = null!;

    public int SubdivisionId { get; set; }

    public Subdivision Subdivision { get; set; } = null!;

    public int CharacteristicId { get; set; }

    public SubdivisionCharacteristic Characteristic { get; set; } = null!;

    public string? Unit { get; set; }

    public DateOnly EffectiveDate { get; set; }

    public decimal Value { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
