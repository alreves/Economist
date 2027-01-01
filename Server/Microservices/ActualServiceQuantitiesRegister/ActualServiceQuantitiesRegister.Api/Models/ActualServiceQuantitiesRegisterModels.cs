using Economist.Documents;

namespace ActualServiceQuantitiesRegister.Api.Models;

public sealed class ActualServiceQuantitiesRegisterWorkspaceDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public PageInfo Pagination { get; set; } = new();

    public IReadOnlyList<ActualServiceQuantitiesRegisterEntryDto> Entries { get; set; } = [];
}

public sealed class ActualServiceQuantitiesRegisterEntryDto
{
    public int Id { get; set; }

    public string SourceDocumentId { get; set; } = "0";

    public string SourceDocumentNumber { get; set; } = string.Empty;

    public DateOnly PeriodMonth { get; set; }

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int ProvidedServiceId { get; set; }

    public string ProvidedServiceName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
}
