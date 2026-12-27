using System.Text.Json.Serialization;
using Economist.DataAccess.Entities;

namespace Economist.Data.Models;

public class IncomeExpensesInputListItemDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public IncomeExpensesTypes TypeId { get; set; }

    public DateOnly OperationDate { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int LineCount { get; set; }

    public decimal Total { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }
}

public class IncomeExpensesInputDetailsDto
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

public class IncomeExpensesInputFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public IncomeExpensesTypes TypeId { get; set; }

    public DateOnly OperationDate { get; set; }

    public int? SubdivisionId { get; set; }

    public IReadOnlyList<IncomeExpensesInputFormLineDto> Lines { get; set; } = [];

    public IReadOnlyList<IncomeExpensesInputFormOptionDto> Articles { get; set; } = [];

    public IReadOnlyList<IncomeExpensesInputFormOptionDto> Subdivisions { get; set; } = [];
}

public class IncomeExpensesInputFormLineDto
{
    public int? Id { get; set; }

    public int? ArticleId { get; set; }

    public string? ArticleName { get; set; }

    public decimal? Amount { get; set; }
}

public class IncomeExpensesInputFormOptionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
