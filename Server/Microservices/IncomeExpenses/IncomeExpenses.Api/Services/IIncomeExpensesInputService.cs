using Economist.Documents;
using IncomeExpenses.Api.Models;
using IncomeExpenses.DataAccess.Entities;

namespace IncomeExpenses.Api.Services;

public interface IIncomeExpensesInputService
{
    Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IncomeExpensesInputDto>> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IncomeExpensesInputListItemDto>> GetListByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IncomeExpensesInputListItemDto>> GetListByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<PagedResult<IncomeExpensesInputListItemDto>> GetListByMonthPageAsync(
        int year,
        int month,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<PagedResult<IncomeExpensesInputListItemDto>> GetListByPeriodPageAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<IncomeExpensesTypeCountsDto> GetTypeCountsByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId = null,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesInputDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesInputDetailsDto?> GetDetailsByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesInputDto> CreateAsync(
        SaveIncomeExpensesInputDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<IncomeExpensesInputDto?> UpdateAsync(
        ulong id,
        SaveIncomeExpensesInputDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(ulong id, CancellationToken cancellationToken = default);
}
