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
    [Required(ErrorMessage = "Поле «Наименование» обязательно.")]
    [MaxLength(200, ErrorMessage = "Наименование не должно превышать 200 символов.")]
    public string Name { get; set; } = string.Empty;

    public bool IsFolder { get; set; }

    public IncomeExpensesTypes? TypeId { get; set; }

    public int? ParentId { get; set; }
}
