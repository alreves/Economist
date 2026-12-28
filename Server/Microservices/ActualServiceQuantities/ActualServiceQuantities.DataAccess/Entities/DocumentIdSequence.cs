using Economist.Documents;

namespace ActualServiceQuantities.DataAccess.Entities;

public class DocumentIdSequence
{
    public DocumentType DocumentType { get; set; }

    public ulong LastValue { get; set; }
}
