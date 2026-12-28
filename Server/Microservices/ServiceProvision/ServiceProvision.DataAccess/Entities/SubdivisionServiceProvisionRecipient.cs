namespace ServiceProvision.DataAccess.Entities;

public class SubdivisionServiceProvisionRecipient
{
    public int Id { get; set; }

    public ulong DocumentId { get; set; }

    public SubdivisionServiceProvisionDocument Document { get; set; } = null!;

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;
}
