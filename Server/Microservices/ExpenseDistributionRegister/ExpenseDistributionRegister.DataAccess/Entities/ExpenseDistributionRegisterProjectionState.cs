namespace ExpenseDistributionRegister.DataAccess.Entities;

public class ExpenseDistributionRegisterProjectionState
{
    public string SourceDocumentType { get; set; } = string.Empty;

    public ulong SourceDocumentId { get; set; }

    public string SourceDocumentNumber { get; set; } = string.Empty;

    public long LastVersion { get; set; }

    public Guid LastEventId { get; set; }

    public DateTime UpdatedAt { get; set; }
}
