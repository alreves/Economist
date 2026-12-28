using Organization.Api.Models;

namespace Organization.Api.Services;

public interface ISubdivisionCharacteristicRegisterService
{
    Task<IReadOnlyList<SubdivisionCharacteristicRegisterEntryDto>> GetAsync(
        DateOnly? asOfDate = null,
        int? subdivisionId = null,
        int? characteristicId = null,
        CancellationToken cancellationToken = default);

    Task<SubdivisionCharacteristicRegisterEntryDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);
}
