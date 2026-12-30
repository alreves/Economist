namespace Register.Api.Models;

public sealed class RegisterCalculationEntryDto
{
    public string SourceDocumentType { get; set; } = string.Empty;

    public string SourceDocumentId { get; set; } = "0";

    public string SourceDocumentNumber { get; set; } = string.Empty;

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public int TypeId { get; set; }

    public int IncomeExpenseKindId { get; set; }

    public decimal Amount { get; set; }

    public DateOnly OperationDate { get; set; }
}
