using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Economist.Documents;
using IncomeExpenses.DataAccess.Entities;

namespace IncomeExpenses.Api.Models;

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

public class IncomeExpensesInputFormDto
{
    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? Id { get; set; }

    public string? DocumentNumber { get; set; }

    public IncomeExpensesTypes TypeId { get; set; }

    public DateOnly OperationDate { get; set; }

    public int? SubdivisionId { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }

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

public class IncomeExpensesWorkspaceDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public PageInfo Pagination { get; set; } = new();

    public int IncomeCount { get; set; }

    public int ExpenseCount { get; set; }

    public IReadOnlyList<IncomeExpensesInputListItemDto> Inputs { get; set; } = [];

    public IReadOnlyList<IncomeExpensesInputFormOptionDto> Subdivisions { get; set; } = [];
}

public sealed record IncomeExpensesTypeCountsDto(
    int IncomeCount,
    int ExpenseCount);
