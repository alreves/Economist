using Economist.Documents;
using Organization.Api.Models;

namespace Organization.Api.Services;

public interface ISubdivisionCharacteristicDocumentService
{
    Task<IReadOnlyList<SubdivisionCharacteristicDocumentDto>> GetAllAsync(
        int? subdivisionId = null,
        int? characteristicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionCharacteristicDocumentListItemDto>> GetListAsync(
        int? subdivisionId = null,
        int? characteristicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<SubdivisionCharacteristicDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<SubdivisionCharacteristicDocumentDto> CreateAsync(
        SaveSubdivisionCharacteristicDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<SubdivisionCharacteristicDocumentDto?> UpdateAsync(
        ulong id,
        SaveSubdivisionCharacteristicDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(ulong id, CancellationToken cancellationToken = default);
}
