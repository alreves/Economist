using Economist.Documents;
using IncomeExpenses.Api.Models;
using IncomeExpenses.DataAccess.Entities;

namespace IncomeExpenses.Api.Services;

public interface IIncomeExpensesWorkspaceService
{
    Task<IncomeExpensesWorkspaceDto> GetByMonthAsync(
        int? year,
        int? month,
        int? subdivisionId,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesInputFormDto?> GetFormAsync(
        ulong? id,
        IncomeExpensesTypes? typeId,
        DateOnly? operationDate,
        CancellationToken cancellationToken = default);
}
