namespace ActualServiceQuantities.DataAccess.Entities;

public class ProvidedService
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsFolder { get; set; }

    public int? ParentId { get; set; }

    public ProvidedService? Parent { get; set; }

    public ICollection<ProvidedService> Children { get; set; } = new List<ProvidedService>();

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
