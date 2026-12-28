using ServiceProvision.Api.Models;

namespace ServiceProvision.Api.Services;

public interface ISubdivisionServiceProvisionWorkspaceService
{
    Task<SubdivisionServiceProvisionWorkspaceDto> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<SubdivisionServiceProvisionDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? periodMonth,
        CancellationToken cancellationToken = default);
}
