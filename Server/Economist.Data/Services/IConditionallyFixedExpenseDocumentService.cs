using Economist.Data.Models;

namespace Economist.Data.Services;

public interface IConditionallyFixedExpenseDocumentService
{
    Task<IReadOnlyList<ConditionallyFixedExpenseDocumentDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<ConditionallyFixedExpenseDocumentDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ConditionallyFixedExpenseDocumentDto> CreateAsync(
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<ConditionallyFixedExpenseDocumentDto?> UpdateAsync(
        int id,
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
