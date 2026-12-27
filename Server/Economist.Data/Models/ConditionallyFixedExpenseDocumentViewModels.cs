using System.Text.Json.Serialization;

namespace Economist.Data.Models;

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

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }
}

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

    public IReadOnlyList<ConditionallyFixedExpenseAllocationDetailsDto> Allocations { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
}

public class ConditionallyFixedExpenseAllocationDetailsDto
{
    public int Id { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public decimal CharacteristicValue { get; set; }

    public decimal Amount { get; set; }
}

public class ConditionallyFixedExpenseDocumentFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public DateOnly OperationDate { get; set; }

    public int? ArticleId { get; set; }

    public int? CharacteristicId { get; set; }

    public decimal? TotalAmount { get; set; }

    public IReadOnlyList<ConditionallyFixedExpenseFormLineDto> Lines { get; set; } = [];

    public IReadOnlyList<ConditionallyFixedExpenseFormOptionDto> Articles { get; set; } = [];

    public IReadOnlyList<ConditionallyFixedExpenseFormOptionDto> Characteristics { get; set; } = [];

    public IReadOnlyList<ConditionallyFixedExpenseFormOptionDto> Subdivisions { get; set; } = [];
}

public class ConditionallyFixedExpenseFormLineDto
{
    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;
}

public class ConditionallyFixedExpenseFormOptionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Unit { get; set; }
}
