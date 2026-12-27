using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Economist.Data.Models;

public class ConditionallyFixedExpenseDocumentDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public DateOnly OperationDate { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public int CharacteristicId { get; set; }

    public string CharacteristicName { get; set; } = string.Empty;

    public string? CharacteristicUnit { get; set; }

    public decimal TotalAmount { get; set; }

    public IReadOnlyList<ConditionallyFixedExpenseAllocationDto> Allocations { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
}

public class ConditionallyFixedExpenseAllocationDto
{
    public int Id { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public decimal CharacteristicValue { get; set; }

    public decimal Amount { get; set; }
}

public class SaveConditionallyFixedExpenseDocumentDto
{
    public DateOnly OperationDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите статью расходов.")]
    public int ArticleId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите характеристику для распределения.")]
    public int CharacteristicId { get; set; }

    [Range(0.01, 999999999999.99, ErrorMessage = "Укажите сумму больше нуля.")]
    public decimal TotalAmount { get; set; }

    [MinLength(1, ErrorMessage = "Добавьте хотя бы одно подразделение.")]
    [MaxLength(100, ErrorMessage = "Нельзя распределить расход более чем на 100 подразделений.")]
    public List<int> SubdivisionIds { get; set; } = [];
}
