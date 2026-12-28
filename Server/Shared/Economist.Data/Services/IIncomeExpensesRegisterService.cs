using Economist.Data.Models;

namespace Economist.Data.Services;

public interface IIncomeExpensesRegisterService
{
    Task<IReadOnlyList<IncomeExpensesRegisterEntryDto>> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesRegisterEntryDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);
}
