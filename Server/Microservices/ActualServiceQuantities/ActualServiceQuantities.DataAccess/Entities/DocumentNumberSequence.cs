namespace ActualServiceQuantities.DataAccess.Entities;

public class DocumentNumberSequence
{
    public int Year { get; set; }

    public string Prefix { get; set; } = string.Empty;

    public int LastValue { get; set; }
}
