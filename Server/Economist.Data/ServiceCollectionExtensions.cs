using Economist.Data.Services;
using Economist.DataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Economist.Data;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEconomistData(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("EconomistDb")
            ?? throw new InvalidOperationException("Connection string 'EconomistDb' is not configured.");

        services.AddDbContext<EconomistDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<ISubdivisionService, SubdivisionService>();
        services.AddScoped<IIncomeExpensesItemService, IncomeExpensesItemService>();
        services.AddScoped<IIncomeExpensesInputService, IncomeExpensesInputService>();
        services.AddScoped<IIncomeExpensesRegisterService, IncomeExpensesRegisterService>();

        return services;
    }
}

