namespace ActualServiceQuantitiesRegister.DataAccess.Entities;

public class ActualServiceQuantityRegisterEntry
{
    public int Id { get; set; }

    public ulong SourceDocumentId { get; set; }

    public string SourceDocumentNumber { get; set; } = string.Empty;

    public DateOnly PeriodMonth { get; set; }

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int ProvidedServiceId { get; set; }

    public string ProvidedServiceName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public DateTime CreatedAt { get; set; }
}
