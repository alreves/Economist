using Economist.Data.Models;

namespace Economist.Data.Articles;

public interface IIncomeExpensesItemClient
{
    Task<IReadOnlyList<IncomeExpensesItemDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IncomeExpensesItemDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IncomeExpensesItemDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesItemDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IncomeExpensesItemDto> CreateAsync(
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default);

    Task<IncomeExpensesItemDto?> UpdateAsync(
        int id,
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
