using System.ComponentModel.DataAnnotations;

namespace ActualServiceQuantities.Api.Models;

public class ProvidedServiceDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsFolder { get; set; }

    public int? ParentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public class SaveProvidedServiceDto
{
    [Required(ErrorMessage = "Поле «Наименование» обязательно.")]
    [MaxLength(200, ErrorMessage = "Наименование не должно превышать 200 символов.")]
    public string Name { get; set; } = string.Empty;

    public bool IsFolder { get; set; }

    public int? ParentId { get; set; }
}

public class ProvidedServicesWorkspaceDto
{
    public IReadOnlyList<ProvidedServiceDto> Children { get; set; } = [];

    public IReadOnlyList<ProvidedServiceDto> Path { get; set; } = [];

    public IReadOnlyList<ProvidedServiceDto> All { get; set; } = [];
}
