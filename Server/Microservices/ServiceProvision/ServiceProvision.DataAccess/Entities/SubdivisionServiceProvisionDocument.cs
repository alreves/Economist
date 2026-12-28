namespace ServiceProvision.DataAccess.Entities;

public class SubdivisionServiceProvisionDocument
{
    public ulong Id { get; set; }

    public int ExecutorSubdivisionId { get; set; }

    public string ExecutorSubdivisionName { get; set; } = string.Empty;

    public int DistributionMethodId { get; set; }

    public ServiceProvisionDistributionMethod DistributionMethod { get; set; } = null!;

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public ICollection<SubdivisionServiceProvisionRecipient> Recipients { get; set; } =
        new List<SubdivisionServiceProvisionRecipient>();
}
