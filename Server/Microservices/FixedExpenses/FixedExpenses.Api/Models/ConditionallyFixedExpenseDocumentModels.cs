using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using FixedExpenses.DataAccess.Entities;

namespace FixedExpenses.Api.Models;

public class ConditionallyFixedExpenseDocumentDetailsDto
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

public class ConditionallyFixedExpenseDocumentListItemDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public DateOnly OperationDate { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public int CharacteristicId { get; set; }

    public string CharacteristicName { get; set; } = string.Empty;

    public string? CharacteristicUnit { get; set; }

    public decimal TotalAmount { get; set; }

    public int SubdivisionCount { get; set; }

    public IReadOnlyList<string> SubdivisionNames { get; set; } = [];
}

public class ConditionallyFixedExpenseAllocationDto
{
    public int Id { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public decimal CharacteristicValue { get; set; }

    public decimal Amount { get; set; }
}

public class SaveConditionallyFixedExpenseDocumentRequest
{
    public DateOnly OperationDate { get; set; }

    [Range(1, int.MaxValue)]
    public int ArticleId { get; set; }

    [Range(1, int.MaxValue)]
    public int CharacteristicId { get; set; }

    [Range(0.01, 999999999999.99)]
    public decimal TotalAmount { get; set; }

    [MinLength(1)]
    [MaxLength(100)]
    public List<int> SubdivisionIds { get; set; } = [];
}

public static class FixedExpenseDocumentType
{
    public const DocumentType Value = DocumentType.ConditionallyFixedExpense;
}
