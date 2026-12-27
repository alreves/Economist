using Economist.Data.Models;

namespace Economist.Data.FixedExpenses;

public interface IConditionallyFixedExpenseDocumentClient
{
    Task<IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<ConditionallyFixedExpenseDocumentDetailsDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<ConditionallyFixedExpenseDocumentDetailsDto> CreateAsync(
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<ConditionallyFixedExpenseDocumentDetailsDto?> UpdateAsync(
        ulong id,
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default);
}
