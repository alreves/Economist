using FinancialReports.Api.Clients;
using FinancialReports.Api.Models;

namespace FinancialReports.Api.Services;

public sealed class FinancialReportService
{
    private readonly IRegisterReportClient _registerClient;
    private readonly IOrganizationReportClient _organizationClient;
    private readonly IActualServiceReportClient _actualServiceClient;
    private readonly IServiceProvisionReportClient _serviceProvisionClient;
    private readonly IExpenseDistributionReportClient _expenseDistributionClient;
    private readonly FinancialReportBuilder _builder;

    public FinancialReportService(
        IRegisterReportClient registerClient,
        IOrganizationReportClient organizationClient,
        IActualServiceReportClient actualServiceClient,
        IServiceProvisionReportClient serviceProvisionClient,
        IExpenseDistributionReportClient expenseDistributionClient,
        FinancialReportBuilder builder)
    {
        _registerClient = registerClient;
        _organizationClient = organizationClient;
        _actualServiceClient = actualServiceClient;
        _serviceProvisionClient = serviceProvisionClient;
        _expenseDistributionClient = expenseDistributionClient;
        _builder = builder;
    }

    public async Task<FinancialReportsWorkspaceDto> GetAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new ArgumentException("Некорректный период.");
        }

        var periodStart = new DateOnly(year, month, 1);
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);
        var entriesTask = _registerClient.GetYearEntriesAsync(year, cancellationToken);
        var hierarchyTask = _organizationClient.GetHierarchyAsync(cancellationToken);
        var characteristicsTask = _organizationClient.GetCharacteristicsAsync(cancellationToken);
        var characteristicValuesTask = _organizationClient.GetCharacteristicValuesAsync(
            periodEnd,
            cancellationToken);
        var actualServicesTask = _actualServiceClient.GetMonthTotalsAsync(
            year,
            month,
            cancellationToken);
        var serviceProvisionMethodsTask = _serviceProvisionClient.GetMonthMethodsAsync(
            year,
            month,
            cancellationToken);
        var distributionPairsTask = _expenseDistributionClient.GetMonthPairsAsync(
            year,
            month,
            cancellationToken);

        await Task.WhenAll(
            entriesTask,
            hierarchyTask,
            characteristicsTask,
            characteristicValuesTask,
            actualServicesTask,
            serviceProvisionMethodsTask,
            distributionPairsTask);

        return _builder.Build(
            year,
            month,
            await entriesTask,
            await hierarchyTask,
            await characteristicsTask,
            await characteristicValuesTask,
            await actualServicesTask,
            await serviceProvisionMethodsTask,
            await distributionPairsTask);
    }
}
