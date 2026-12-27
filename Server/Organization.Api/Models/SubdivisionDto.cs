using System.ComponentModel.DataAnnotations;

namespace Organization.Api.Models;

public class SubdivisionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsFolder { get; set; }

    public int? ParentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public class SaveSubdivisionDto
{
    [Required(ErrorMessage = "Поле «Наименование» обязательно.")]
    [MaxLength(200, ErrorMessage = "Наименование не должно превышать 200 символов.")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000, ErrorMessage = "Описание не должно превышать 2000 символов.")]
    public string? Description { get; set; }

    public bool IsFolder { get; set; }

    public int? ParentId { get; set; }
}
