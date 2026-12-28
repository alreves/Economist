using Economist.Data.Models;

namespace Economist.Data.Services;

public interface IConditionallyFixedExpenseDocumentService
{
    Task<IReadOnlyList<ConditionallyFixedExpenseDocumentDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<ConditionallyFixedExpenseDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<ConditionallyFixedExpenseDocumentDto> CreateAsync(
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<ConditionallyFixedExpenseDocumentDto?> UpdateAsync(
        ulong id,
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(ulong id, CancellationToken cancellationToken = default);
}
