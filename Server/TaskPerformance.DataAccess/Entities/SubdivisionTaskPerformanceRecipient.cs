namespace TaskPerformance.DataAccess.Entities;

public class SubdivisionTaskPerformanceRecipient
{
    public int Id { get; set; }

    public ulong DocumentId { get; set; }

    public SubdivisionTaskPerformanceDocument Document { get; set; } = null!;

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;
}
