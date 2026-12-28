using ActualServiceQuantities.Api.Models;

namespace ActualServiceQuantities.Api.Services;

public interface IActualServiceQuantityWorkspaceService
{
    Task<ActualServiceQuantitiesWorkspaceDto> GetByMonthAsync(
        int year,
        int month,
        int? serviceParentId,
        CancellationToken cancellationToken = default);

    Task<ActualServiceQuantityDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? periodMonth,
        CancellationToken cancellationToken = default);
}
