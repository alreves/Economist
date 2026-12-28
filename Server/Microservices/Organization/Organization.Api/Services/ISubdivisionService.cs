using Organization.Api.Models;

namespace Organization.Api.Services;

public interface ISubdivisionService
{
    Task<IReadOnlyList<SubdivisionDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<SubdivisionDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<SubdivisionDto> CreateAsync(SaveSubdivisionDto model, CancellationToken cancellationToken = default);

    Task<SubdivisionDto?> UpdateAsync(int id, SaveSubdivisionDto model, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
