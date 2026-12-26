using Economist.DataAccess.Entities;

namespace Economist.Data.Models;

public class IncomeExpensesRegisterEntryDto
{
    public int Id { get; set; }

    public int? InputId { get; set; }

    public int? InputLineId { get; set; }

    public int? ConditionallyFixedExpenseDocumentId { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public IncomeExpensesTypes TypeId { get; set; }

    public DateOnly OperationDate { get; set; }

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
