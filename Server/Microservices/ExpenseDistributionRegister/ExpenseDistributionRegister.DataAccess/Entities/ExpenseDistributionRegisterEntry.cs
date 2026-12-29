namespace ExpenseDistributionRegister.DataAccess.Entities;

public class ExpenseDistributionRegisterEntry
{
    public int Id { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public int? Level { get; set; }
}
