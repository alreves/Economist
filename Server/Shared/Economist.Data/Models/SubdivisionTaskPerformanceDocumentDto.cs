using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Economist.Data.Models;

public class SubdivisionTaskPerformanceDocumentDto
{
    [JsonConverter(typeof(UInt64StringJsonConverter))]
    public ulong Id { get; set; }

    public int ExecutorSubdivisionId { get; set; }

    public string ExecutorSubdivisionName { get; set; } = string.Empty;

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public IReadOnlyList<SubdivisionTaskPerformanceRecipientDto> Recipients { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }
}

public class SubdivisionTaskPerformanceRecipientDto
{
    public int Id { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;
}

public class SaveSubdivisionTaskPerformanceDocumentDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Выберите подразделение-исполнителя.")]
    public int ExecutorSubdivisionId { get; set; }

    public DateOnly PeriodMonth { get; set; }

    [MinLength(1, ErrorMessage = "Выберите хотя бы одно подразделение-получателя.")]
    [MaxLength(100, ErrorMessage = "Нельзя выбрать более 100 подразделений-получателей.")]
    public List<int> RecipientSubdivisionIds { get; set; } = [];
}
