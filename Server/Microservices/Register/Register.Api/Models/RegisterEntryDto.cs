namespace Register.Api.Models;

public class RegisterEntryDto
{
    public int Id { get; set; }
    public int DocumentType { get; set; }
    public string DocumentTypeName { get; set; } = string.Empty;
    public string DocumentId { get; set; } = "0";
    public string DocumentNumber { get; set; } = string.Empty;
    public string? InputId { get; set; }
    public int? InputLineId { get; set; }
    public string? ConditionallyFixedExpenseDocumentId { get; set; }
    public int SubdivisionId { get; set; }
    public string SubdivisionName { get; set; } = string.Empty;
    public int SourceSubdivisionId { get; set; }
    public string SourceSubdivisionName { get; set; } = string.Empty;
    public int ArticleId { get; set; }
    public string ArticleName { get; set; } = string.Empty;
    public int TypeId { get; set; }
    public int IncomeExpenseKindId { get; set; }
    public string IncomeExpenseKindName { get; set; } = string.Empty;
    public DateOnly OperationDate { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
