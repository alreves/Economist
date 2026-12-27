using Economist.Data.Services;
using Economist.Data.Organization;
using Economist.Data.Register;
using Economist.Data.FixedExpenses;
using Economist.Data.Articles;
using Economist.Data.UserSettings;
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
        services.AddScoped<IIncomeExpensesItemClient, LocalIncomeExpensesItemClient>();
        services.AddScoped<IIncomeExpensesInputService, IncomeExpensesInputService>();
        services.AddScoped<IIncomeExpensesRegisterService, IncomeExpensesRegisterService>();
        services.AddScoped<ISubdivisionCharacteristicService, SubdivisionCharacteristicService>();
        services.AddScoped<ISubdivisionCharacteristicDocumentService, SubdivisionCharacteristicDocumentService>();
        services.AddScoped<ISubdivisionCharacteristicRegisterService, SubdivisionCharacteristicRegisterService>();
        services.AddScoped<ISubdivisionTaskPerformanceDocumentService, SubdivisionTaskPerformanceDocumentService>();
        services.AddScoped<IUserSettingService, UserSettingService>();
        services.AddScoped<IUserSettingClient, LocalUserSettingClient>();
        services.AddScoped<IConditionallyFixedExpenseDocumentService, ConditionallyFixedExpenseDocumentService>();
        services.AddScoped<IDocumentIdService, DocumentIdService>();
        services.AddScoped<IDocumentNumberService, DocumentNumberService>();
        services.AddScoped<IOrganizationDirectoryClient, LocalOrganizationDirectoryClient>();
        services.AddScoped<IIncomeExpensesRegisterClient, LocalIncomeExpensesRegisterClient>();
        services.AddScoped<
            IConditionallyFixedExpenseDocumentClient,
            LocalConditionallyFixedExpenseDocumentClient>();
        services.AddScoped<LegacyRegisterOutboxBackfillService>();

        return services;
    }
}

