using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Economist.DataAccess.Entities;

namespace Economist.Data.Models;

public class IncomeExpensesInputDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public IncomeExpensesTypes TypeId { get; set; }

    public DateOnly OperationDate { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public IReadOnlyList<IncomeExpensesInputLineDto> Lines { get; set; } = [];

    public decimal Total { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
}

public class IncomeExpensesInputLineDto
{
    public int Id { get; set; }

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

}

public class SaveIncomeExpensesInputDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Выберите подразделение.")]
    public int SubdivisionId { get; set; }

    public IncomeExpensesTypes TypeId { get; set; }

    public DateOnly OperationDate { get; set; }

    [MinLength(1, ErrorMessage = "Добавьте хотя бы одну строку.")]
    [MaxLength(100, ErrorMessage = "В одном вводе может быть не более 100 строк.")]
    public List<SaveIncomeExpensesInputLineDto> Lines { get; set; } = [];
}

public class SaveIncomeExpensesInputLineDto
{
    public int? Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите статью.")]
    public int ArticleId { get; set; }

    [Range(0.01, 999999999999.99, ErrorMessage = "Укажите сумму больше нуля.")]
    public decimal Amount { get; set; }

}
