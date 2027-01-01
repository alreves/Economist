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
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null,
        IncomeExpensesTypes? typeId = null);

    Task<IncomeExpensesWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null,
        IncomeExpensesTypes? typeId = null);

    Task<IncomeExpensesInputFormDto?> GetFormAsync(
        ulong? id,
        IncomeExpensesTypes? typeId,
        DateOnly? operationDate,
        CancellationToken cancellationToken = default);
}
