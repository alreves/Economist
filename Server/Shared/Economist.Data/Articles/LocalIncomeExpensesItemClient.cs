using Economist.Data.Models;
using Economist.Data.Services;

namespace Economist.Data.Articles;

public sealed class LocalIncomeExpensesItemClient : IIncomeExpensesItemClient
{
    private readonly IIncomeExpensesItemService _service;

    public LocalIncomeExpensesItemClient(IIncomeExpensesItemService service)
    {
        _service = service;
    }

    public Task<IReadOnlyList<IncomeExpensesItemDto>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        _service.GetAllAsync(cancellationToken);

    public Task<IReadOnlyList<IncomeExpensesItemDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default) =>
        _service.GetChildrenAsync(parentId, cancellationToken);

    public Task<IReadOnlyList<IncomeExpensesItemDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _service.GetPathAsync(id, cancellationToken);

    public Task<IncomeExpensesItemDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _service.GetByIdAsync(id, cancellationToken);

    public Task<IncomeExpensesItemDto> CreateAsync(
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default) =>
        _service.CreateAsync(model, cancellationToken);

    public Task<IncomeExpensesItemDto?> UpdateAsync(
        int id,
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default) =>
        _service.UpdateAsync(id, model, cancellationToken);

    public Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _service.DeleteAsync(id, cancellationToken);
}
