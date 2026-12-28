using ActualServiceQuantities.Api.Models;

namespace ActualServiceQuantities.Api.Services;

public interface IProvidedServiceService
{
    Task<IReadOnlyList<ProvidedServiceDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProvidedServiceDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProvidedServiceDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ProvidedServiceDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ProvidedServiceDto> CreateAsync(
        SaveProvidedServiceDto model,
        CancellationToken cancellationToken = default);

    Task<ProvidedServiceDto?> UpdateAsync(
        int id,
        SaveProvidedServiceDto model,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
}
