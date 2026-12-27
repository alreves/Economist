using System.ComponentModel.DataAnnotations;
using Articles.DataAccess.Entities;

namespace Articles.Api.Models;

public class IncomeExpensesItemDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsFolder { get; set; }

    public IncomeExpensesTypes? TypeId { get; set; }

    public int? ParentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public class SaveIncomeExpensesItemDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public bool IsFolder { get; set; }

    public IncomeExpensesTypes? TypeId { get; set; }

    public int? ParentId { get; set; }
}

public class IncomeExpensesItemsWorkspaceDto
{
    public IReadOnlyList<IncomeExpensesItemDto> Children { get; set; } = [];

    public IReadOnlyList<IncomeExpensesItemDto> Path { get; set; } = [];

    public IReadOnlyList<IncomeExpensesItemDto> All { get; set; } = [];
}
