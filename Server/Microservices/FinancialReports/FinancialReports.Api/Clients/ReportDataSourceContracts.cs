namespace FinancialReports.Api.Clients;

public sealed record RegisterReportEntry(
    string SourceDocumentType,
    string SourceDocumentNumber,
    int SubdivisionId,
    string SubdivisionName,
    int SourceSubdivisionId,
    string? SourceSubdivisionName,
    int ArticleId,
    string ArticleName,
    int TypeId,
    int IncomeExpenseKindId,
    decimal Amount,
    DateOnly OperationDate);

public interface IRegisterReportClient
{
    Task<DateOnly?> GetLatestPeriodAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RegisterReportEntry>> GetYearEntriesAsync(
        int year,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RegisterReportEntry>> GetPeriodEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);
}

public sealed record OrganizationNode(
    int Id,
    string Name,
    bool IsFolder,
    int? ParentId);

public sealed record SubdivisionCharacteristicDefinition(
    int Id,
    string Name,
    string? Unit);

public sealed record SubdivisionCharacteristicValue(
    int SubdivisionId,
    int CharacteristicId);

public interface IOrganizationReportClient
{
    Task<IReadOnlyList<OrganizationNode>> GetHierarchyAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionCharacteristicDefinition>> GetCharacteristicsAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionCharacteristicValue>> GetCharacteristicValuesAsync(
        DateOnly asOfDate,
        CancellationToken cancellationToken = default);
}

public sealed record ActualServiceReportTotal(
    int SourceSubdivisionId,
    string SourceSubdivisionName,
    int ProvidedServiceId,
    string ProvidedServiceName,
    int RecipientSubdivisionId,
    string RecipientSubdivisionName,
    decimal Quantity);

public interface IActualServiceReportClient
{
    Task<IReadOnlyList<ActualServiceReportTotal>> GetMonthTotalsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);
}

public sealed record ServiceProvisionReportMethod(
    int ExecutorSubdivisionId,
    int DistributionMethodId);

public interface IServiceProvisionReportClient
{
    Task<IReadOnlyList<ServiceProvisionReportMethod>> GetMonthMethodsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);
}

public sealed record ExpenseDistributionReportPair(
    int SourceSubdivisionId,
    string SourceSubdivisionName,
    int RecipientSubdivisionId,
    string RecipientSubdivisionName,
    int? Level);

public interface IExpenseDistributionReportClient
{
    Task<IReadOnlyList<ExpenseDistributionReportPair>> GetMonthPairsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
