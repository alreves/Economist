using Economist.Data.Models;
using Economist.DataAccess.Entities;

namespace Economist.Data.Services;

public interface IIncomeExpensesInputService
{
    Task<IReadOnlyList<IncomeExpensesInputDto>> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesInputDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IncomeExpensesInputDto> CreateAsync(
        SaveIncomeExpensesInputDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<IncomeExpensesInputDto?> UpdateAsync(
        int id,
        SaveIncomeExpensesInputDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
