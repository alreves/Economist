namespace Register.DataAccess.Entities;

public class RegisterProjectionEntry
{
    public int Id { get; set; }

    public string SourceDocumentType { get; set; } = string.Empty;

    public ulong SourceDocumentId { get; set; }

    public string SourceDocumentNumber { get; set; } = string.Empty;

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public int TypeId { get; set; }

    public int IncomeExpenseKindId { get; set; } = 1;

    public DateOnly OperationDate { get; set; }

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
