namespace Economist.DataAccess.Entities;

public class SubdivisionTaskPerformanceDocument
{
    public int Id { get; set; }

    public int ExecutorSubdivisionId { get; set; }

    public Subdivision ExecutorSubdivision { get; set; } = null!;

    public DateOnly PeriodMonth { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public ICollection<SubdivisionTaskPerformanceRecipient> Recipients { get; set; } =
        new List<SubdivisionTaskPerformanceRecipient>();
}
