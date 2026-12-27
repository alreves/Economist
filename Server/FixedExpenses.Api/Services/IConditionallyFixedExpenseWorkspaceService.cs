using FixedExpenses.Api.Models;

namespace FixedExpenses.Api.Services;

public interface IConditionallyFixedExpenseWorkspaceService
{
    Task<ConditionallyFixedExpenseWorkspaceDto> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<ConditionallyFixedExpenseDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? operationDate,
        CancellationToken cancellationToken = default);
}
