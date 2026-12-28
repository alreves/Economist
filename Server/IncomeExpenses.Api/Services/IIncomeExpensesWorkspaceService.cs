using IncomeExpenses.Api.Models;
using IncomeExpenses.DataAccess.Entities;

namespace IncomeExpenses.Api.Services;

public interface IIncomeExpensesWorkspaceService
{
    Task<IncomeExpensesWorkspaceDto> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesInputFormDto?> GetFormAsync(
        ulong? id,
        IncomeExpensesTypes? typeId,
        DateOnly? operationDate,
        CancellationToken cancellationToken = default);
}
