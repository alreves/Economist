namespace Organization.DataAccess.Entities;

public class SubdivisionCharacteristicDocument
{
    public ulong Id { get; set; }

    public DateOnly EffectiveDate { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public ICollection<SubdivisionCharacteristicDocumentLine> Lines { get; set; } =
        new List<SubdivisionCharacteristicDocumentLine>();
}
