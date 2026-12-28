namespace Organization.DataAccess.Entities;

public class Subdivision
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsFolder { get; set; }

    public int? ParentId { get; set; }

    public Subdivision? Parent { get; set; }

    public ICollection<Subdivision> Children { get; set; } = new List<Subdivision>();

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
