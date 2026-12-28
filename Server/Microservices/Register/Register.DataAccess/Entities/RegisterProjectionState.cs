namespace Register.DataAccess.Entities;

public class RegisterProjectionState
{
    public string SourceDocumentType { get; set; } = string.Empty;

    public ulong SourceDocumentId { get; set; }

    public string SourceDocumentNumber { get; set; } = string.Empty;

    public long LastVersion { get; set; }

    public Guid LastEventId { get; set; }

    public DateTime UpdatedAt { get; set; }
}
