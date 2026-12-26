using Economist.Data.Models;

namespace Economist.Data.Services;

public interface ISubdivisionCharacteristicDocumentService
{
    Task<IReadOnlyList<SubdivisionCharacteristicDocumentDto>> GetAllAsync(
        int? subdivisionId = null,
        int? characteristicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default);

    Task<SubdivisionCharacteristicDocumentDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<SubdivisionCharacteristicDocumentDto> CreateAsync(
        SaveSubdivisionCharacteristicDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<SubdivisionCharacteristicDocumentDto?> UpdateAsync(
        int id,
        SaveSubdivisionCharacteristicDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
