using Economist.DataAccess.Entities;
using System.Text.Json.Serialization;

namespace Economist.Data.Models;

public class IncomeExpensesRegisterEntryDto
{
    public int Id { get; set; }

    public DocumentType DocumentType { get; set; }

    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong DocumentId { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? InputId { get; set; }

    public int? InputLineId { get; set; }

    [JsonConverter(typeof(NullableUInt64StringJsonConverter))]
    public ulong? ConditionallyFixedExpenseDocumentId { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public IncomeExpensesTypes TypeId { get; set; }

    public DateOnly OperationDate { get; set; }

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
