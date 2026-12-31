namespace ExpenseDistributionRegister.Api.Models;

public sealed class ExpenseDistributionRegisterWorkspaceDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public IReadOnlyList<ExpenseDistributionRegisterEntryDto> Entries { get; set; } = [];
}

public sealed class ExpenseDistributionRegisterEntryDto
{
    public int Id { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public int? Level { get; set; }
}

public sealed class ExpenseDistributionRegisterPairDto
{
    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public int? Level { get; set; }
}
