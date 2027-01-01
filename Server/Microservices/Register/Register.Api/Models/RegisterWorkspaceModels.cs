using Economist.Documents;

namespace Register.Api.Models;

public sealed class RegisterWorkspaceDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public PageInfo Pagination { get; set; } = new();

    public RegisterSummaryDto Summary { get; set; } = new();

    public IReadOnlyList<RegisterWorkspaceSubdivisionDto> Subdivisions { get; set; } = [];

    public IReadOnlyList<RegisterEntryDto> Entries { get; set; } = [];
}

public sealed class RegisterSummaryDto
{
    public decimal IncomeAmount { get; set; }

    public decimal ExpenseAmount { get; set; }

    public decimal Balance { get; set; }
}

public sealed class RegisterWorkspaceSubdivisionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
