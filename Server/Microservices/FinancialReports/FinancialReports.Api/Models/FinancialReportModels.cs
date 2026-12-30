namespace FinancialReports.Api.Models;

public sealed class FinancialReportsWorkspaceDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public DateOnly PeriodStart { get; set; }

    public DateOnly PeriodEnd { get; set; }

    public FinancialReportSummaryDto Summary { get; set; } = new();

    public IReadOnlyList<FinancialResultReportRowDto> FinancialResults { get; set; } = [];

    public IReadOnlyList<FinancialDistributionReportRowDto> IncomeExpenseDistribution { get; set; } = [];

    public IReadOnlyList<FinancialCalculationReportRowDto> IncomeExpenseCalculations { get; set; } = [];

    public IReadOnlyList<FinancialResultDynamicsRowDto> FinancialResultDynamics { get; set; } = [];

    public IReadOnlyList<SubdivisionTransferReportRowDto> SubdivisionTransfers { get; set; } = [];

    public IReadOnlyList<ActualServiceReportRowDto> ActualServices { get; set; } = [];

    public QualityControlReportDto QualityControl { get; set; } = new();
}

public sealed class FinancialReportSummaryDto
{
    public decimal IncomeAmount { get; set; }

    public decimal OwnExpenseAmount { get; set; }

    public decimal IndirectExpenseAmount { get; set; }

    public decimal ExpenseAmount { get; set; }

    public decimal FinancialResult { get; set; }

    public decimal? ProfitabilityPercent { get; set; }

    public decimal TransferAmount { get; set; }

    public decimal InternalGroupTransferAmount { get; set; }

    public decimal ExternalTransferAmount { get; set; }

    public decimal ActualServiceQuantity { get; set; }
}

public sealed class FinancialResultReportRowDto
{
    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public bool IsGroup { get; set; }

    public int? ParentId { get; set; }

    public int Level { get; set; }

    public decimal IncomeAmount { get; set; }

    public decimal OwnExpenseAmount { get; set; }

    public decimal IndirectExpenseAmount { get; set; }

    public decimal ExpenseAmount { get; set; }

    public decimal FinancialResult { get; set; }

    public decimal? ProfitabilityPercent { get; set; }
}

public sealed class FinancialDistributionReportRowDto
{
    public DateOnly OperationDate { get; set; }

    public string SourceDocumentType { get; set; } = string.Empty;

    public string SourceDocumentTypeName { get; set; } = string.Empty;

    public string SourceDocumentNumber { get; set; } = string.Empty;

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public string SourceGroupName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public string RecipientGroupName { get; set; } = string.Empty;

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public int TypeId { get; set; }

    public string TypeName { get; set; } = string.Empty;

    public int IncomeExpenseKindId { get; set; }

    public string IncomeExpenseKindName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public bool IsInternalTransfer { get; set; }

    public bool IsInternalGroupTransfer { get; set; }
}

public sealed class FinancialCalculationReportRowDto
{
    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public bool IsGroup { get; set; }

    public int? ParentId { get; set; }

    public int Level { get; set; }

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public decimal IncomeAmount { get; set; }

    public decimal OwnExpenseAmount { get; set; }

    public decimal IndirectExpenseAmount { get; set; }

    public decimal ExpenseAmount { get; set; }

    public decimal FinancialResult { get; set; }
}

public sealed class FinancialResultDynamicsRowDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public string MonthKey { get; set; } = string.Empty;

    public decimal IncomeAmount { get; set; }

    public decimal OwnExpenseAmount { get; set; }

    public decimal IndirectExpenseAmount { get; set; }

    public decimal ExpenseAmount { get; set; }

    public decimal FinancialResult { get; set; }

    public decimal? MonthOverMonthChange { get; set; }

    public decimal YearToDateFinancialResult { get; set; }

    public decimal? ProfitabilityPercent { get; set; }
}

public sealed class SubdivisionTransferReportRowDto
{
    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int? SourceGroupId { get; set; }

    public string SourceGroupName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public int? RecipientGroupId { get; set; }

    public string RecipientGroupName { get; set; } = string.Empty;

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public bool IsInternalGroupTransfer { get; set; }
}

public sealed class ActualServiceReportRowDto
{
    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int? SourceGroupId { get; set; }

    public string SourceGroupName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public int? RecipientGroupId { get; set; }

    public string RecipientGroupName { get; set; } = string.Empty;

    public int ProvidedServiceId { get; set; }

    public string ProvidedServiceName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public bool IsInternalGroupTransfer { get; set; }
}

public sealed class QualityControlReportDto
{
    public int ErrorCount { get; set; }

    public int WarningCount { get; set; }

    public IReadOnlyList<QualityControlSummaryRowDto> Summary { get; set; } = [];

    public IReadOnlyList<QualityControlIssueDto> Issues { get; set; } = [];
}

public sealed class QualityControlSummaryRowDto
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Severity { get; set; } = string.Empty;

    public int Count { get; set; }

    public decimal Amount { get; set; }
}

public sealed class QualityControlIssueDto
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Severity { get; set; } = string.Empty;

    public int? SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public decimal? Amount { get; set; }
}
