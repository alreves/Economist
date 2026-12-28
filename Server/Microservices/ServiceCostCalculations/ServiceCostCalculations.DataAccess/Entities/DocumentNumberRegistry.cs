using Economist.Documents;

namespace ServiceCostCalculations.DataAccess.Entities;

public class DocumentNumberRegistry
{
    public ulong DocumentId { get; set; }

    public DocumentType DocumentType { get; set; }

    public int Year { get; set; }

    public string Prefix { get; set; } = string.Empty;

    public int Sequence { get; set; }

    public string Number { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
