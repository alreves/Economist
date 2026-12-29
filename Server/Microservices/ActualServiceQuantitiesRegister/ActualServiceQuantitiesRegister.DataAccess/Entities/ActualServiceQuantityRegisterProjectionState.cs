namespace ActualServiceQuantitiesRegister.DataAccess.Entities;

public class ActualServiceQuantityRegisterProjectionState
{
    public ulong SourceDocumentId { get; set; }

    public string SourceDocumentNumber { get; set; } = string.Empty;

    public long LastVersion { get; set; }

    public Guid LastEventId { get; set; }

    public DateTime UpdatedAt { get; set; }
}
