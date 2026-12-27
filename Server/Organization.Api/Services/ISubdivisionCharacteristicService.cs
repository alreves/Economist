using Organization.Api.Models;

namespace Organization.Api.Services;

public interface ISubdivisionCharacteristicService
{
    Task<IReadOnlyList<SubdivisionCharacteristicDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<SubdivisionCharacteristicDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<SubdivisionCharacteristicDto> CreateAsync(
        SaveSubdivisionCharacteristicDto model,
        CancellationToken cancellationToken = default);

    Task<SubdivisionCharacteristicDto?> UpdateAsync(
        int id,
        SaveSubdivisionCharacteristicDto model,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
