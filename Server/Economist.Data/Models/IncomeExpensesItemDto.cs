using System.ComponentModel.DataAnnotations;
using Economist.DataAccess.Entities;

namespace Economist.Data.Models;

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
