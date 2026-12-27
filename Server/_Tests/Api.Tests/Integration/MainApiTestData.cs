using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests.Integration;

internal static class MainApiTestData
{
    public static async Task<IncomeExpensesItemDto> CreateArticleAsync(
        this ApiTestFactory factory,
        string name,
        Economist.DataAccess.Entities.IncomeExpensesTypes type,
        int? parentId = null)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IIncomeExpensesItemService>();
        return await service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = name,
            TypeId = type,
            ParentId = parentId
        });
    }

    public static async Task<IncomeExpensesItemDto> CreateFolderAsync(
        this ApiTestFactory factory,
        string name)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IIncomeExpensesItemService>();
        return await service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = name,
            IsFolder = true
        });
    }

    public static async Task<IReadOnlyList<IncomeExpensesRegisterEntryDto>> GetRegisterAsync(
        this ApiTestFactory factory,
        int year,
        int month,
        int? subdivisionId = null)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EconomistDbContext>();
        var client = new OutboxRegisterProjectionClient(dbContext);
        return await client.GetByMonthAsync(year, month, subdivisionId);
    }
}
