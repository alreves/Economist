using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;

namespace Economist.Data.Register;

public class LocalIncomeExpensesRegisterClient : IIncomeExpensesRegisterClient
{
    private readonly IncomeExpensesRegisterService _service;

    public LocalIncomeExpensesRegisterClient(EconomistDbContext dbContext)
    {
        _service = new IncomeExpensesRegisterService(dbContext);
    }

    public Task<IReadOnlyList<IncomeExpensesRegisterEntryDto>> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        CancellationToken cancellationToken = default) =>
        _service.GetByMonthAsync(year, month, subdivisionId, cancellationToken);

    public Task<IncomeExpensesRegisterEntryDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _service.GetByIdAsync(id, cancellationToken);
}
