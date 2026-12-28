namespace Organization.DataAccess.Entities;

public class SubdivisionCharacteristicDocumentLine
{
    public int Id { get; set; }

    public ulong DocumentId { get; set; }

    public SubdivisionCharacteristicDocument Document { get; set; } = null!;

    public int SubdivisionId { get; set; }

    public Subdivision Subdivision { get; set; } = null!;

    public int CharacteristicId { get; set; }

    public SubdivisionCharacteristic Characteristic { get; set; } = null!;

    public decimal Value { get; set; }

    public SubdivisionCharacteristicRegisterEntry? RegisterEntry { get; set; }
}
