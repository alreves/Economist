using System.ComponentModel.DataAnnotations;

namespace Organization.Api.Models;

public class SubdivisionCharacteristicDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Unit { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public class SaveSubdivisionCharacteristicDto
{
    [Required(ErrorMessage = "Поле «Наименование» обязательно.")]
    [MaxLength(200, ErrorMessage = "Наименование не должно превышать 200 символов.")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50, ErrorMessage = "Единица измерения не должна превышать 50 символов.")]
    public string? Unit { get; set; }
}
