namespace Organization.DataAccess.Entities;

public class SubdivisionCharacteristic
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Unit { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
