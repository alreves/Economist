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
        CancellationToken cancellationToken = default) =>
        await GetPeriodAsync(
            new DateOnly(year, month, 1),
            new DateOnly(year, month, 1).AddMonths(1).AddDays(-1),
            cancellationToken);

    public async Task<FinancialReportsWorkspaceDto> GetLatestAsync(
        CancellationToken cancellationToken = default)
    {
        var latest = await _registerClient.GetLatestPeriodAsync(cancellationToken)
            ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var latestMonth = new DateOnly(latest.Year, latest.Month, 1);
        return await GetPeriodAsync(
            latestMonth,
            latestMonth.AddMonths(1).AddDays(-1),
            cancellationToken);
    }

    public async Task<FinancialReportsWorkspaceDto> GetPeriodAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        if (from > to
            || from.Year is < 2000 or > 2100
            || to.Year is < 2000 or > 2100)
        {
            throw new ArgumentException("Некорректный период.");
        }

        var periodFrom = from;
        var periodTo = to;
        var periodEnd = to;
        var months = GetMonths(periodFrom, periodTo).ToList();
        var entriesTask = _registerClient.GetPeriodEntriesAsync(
            periodFrom,
            periodTo,
            cancellationToken);
        var hierarchyTask = _organizationClient.GetHierarchyAsync(cancellationToken);
        var characteristicsTask = _organizationClient.GetCharacteristicsAsync(cancellationToken);
        var characteristicValuesTask = _organizationClient.GetCharacteristicValuesAsync(
            periodEnd,
            cancellationToken);
        var actualServicesTasks = months
            .Select(month => _actualServiceClient.GetMonthTotalsAsync(
                month.Year,
                month.Month,
                cancellationToken))
            .ToList();
        var serviceProvisionMethodsTasks = months
            .Select(month => _serviceProvisionClient.GetMonthMethodsAsync(
                month.Year,
                month.Month,
                cancellationToken))
            .ToList();
        var distributionPairsTasks = months
            .Select(month => _expenseDistributionClient.GetMonthPairsAsync(
                month.Year,
                month.Month,
                cancellationToken))
            .ToList();

        await Task.WhenAll(new Task[]
        {
            entriesTask,
            hierarchyTask,
            characteristicsTask,
            characteristicValuesTask
        }.Concat(actualServicesTasks)
            .Concat(serviceProvisionMethodsTasks)
            .Concat(distributionPairsTasks));

        return _builder.BuildPeriod(
            periodFrom,
            periodTo,
            await entriesTask,
            await hierarchyTask,
            await characteristicsTask,
            await characteristicValuesTask,
            (await Task.WhenAll(actualServicesTasks)).SelectMany(x => x).ToList(),
            (await Task.WhenAll(serviceProvisionMethodsTasks)).SelectMany(x => x).ToList(),
            (await Task.WhenAll(distributionPairsTasks)).SelectMany(x => x).ToList());
    }

    private static IEnumerable<DateOnly> GetMonths(DateOnly from, DateOnly to)
    {
        var current = new DateOnly(from.Year, from.Month, 1);
        var final = new DateOnly(to.Year, to.Month, 1);
        while (current <= final)
        {
            yield return current;
            current = current.AddMonths(1);
        }
    }
}
