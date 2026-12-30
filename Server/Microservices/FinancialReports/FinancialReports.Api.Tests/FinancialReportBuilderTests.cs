using FinancialReports.Api.Clients;
using FinancialReports.Api.Services;

namespace FinancialReports.Api.Tests;

public sealed class FinancialReportBuilderTests
{
    private static readonly OrganizationNode RootGroup = new(1, "Клиники", true, null);
    private static readonly OrganizationNode SurgeryGroup = new(2, "Хирургия", true, 1);
    private static readonly OrganizationNode FirstItem = new(10, "Отделение 1", false, 2);
    private static readonly OrganizationNode SecondItem = new(11, "Отделение 2", false, 2);
    private static readonly OrganizationNode ExternalGroup = new(3, "Терапия", true, 1);
    private static readonly OrganizationNode ExternalItem = new(20, "Отделение 3", false, 3);

    [Fact]
    public void Build_AggregatesGroupsWithoutDoubleCountingAndCalculatesSummary()
    {
        var entries = new List<RegisterReportEntry>
        {
            Entry(10, 1, 1, 1, 1000m),
            Entry(11, 1, 1, 1, 600m),
            Entry(10, 2, 1, 1, 400m),
            Entry(10, 2, 1, 2, -100m),
            Entry(11, 2, 1, 1, 500m),
            Entry(11, 2, 1, 2, 150m)
        };

        var result = Build(entries);

        var first = Assert.Single(result.FinancialResults, x => x.SubdivisionId == 10);
        Assert.Equal(1000m, first.IncomeAmount);
        Assert.Equal(400m, first.OwnExpenseAmount);
        Assert.Equal(-100m, first.IndirectExpenseAmount);
        Assert.Equal(300m, first.ExpenseAmount);
        Assert.Equal(700m, first.FinancialResult);

        var group = Assert.Single(result.FinancialResults, x => x.SubdivisionId == 2);
        Assert.True(group.IsGroup);
        Assert.Equal(1600m, group.IncomeAmount);
        Assert.Equal(900m, group.OwnExpenseAmount);
        Assert.Equal(50m, group.IndirectExpenseAmount);
        Assert.Equal(950m, group.ExpenseAmount);
        Assert.Equal(650m, group.FinancialResult);
        Assert.Equal(40.63m, group.ProfitabilityPercent);

        var root = Assert.Single(result.FinancialResults, x => x.SubdivisionId == 1);
        Assert.Equal(group.FinancialResult, root.FinancialResult);
        Assert.Equal(650m, result.Summary.FinancialResult);
        Assert.Equal(950m, result.Summary.ExpenseAmount);
        Assert.Equal(40.63m, result.Summary.ProfitabilityPercent);
    }

    [Fact]
    public void Build_FlagsInternalGroupTransfersAndAggregatesTransfers()
    {
        var entries = new List<RegisterReportEntry>
        {
            Expense(10, 11, 1, 2, 60m),
            Expense(10, 11, 2, 2, 40m),
            Expense(10, 20, 1, 2, 50m)
        };

        var result = Build(entries);

        Assert.Equal(150m, result.Summary.TransferAmount);
        Assert.Equal(100m, result.Summary.InternalGroupTransferAmount);
        Assert.Equal(50m, result.Summary.ExternalTransferAmount);
        Assert.Equal(3, result.SubdivisionTransfers.Count);
        Assert.All(
            result.SubdivisionTransfers.Where(x => x.RecipientSubdivisionId == 11),
            x => Assert.True(x.IsInternalGroupTransfer));
        Assert.False(Assert.Single(
            result.SubdivisionTransfers,
            x => x.RecipientSubdivisionId == 20).IsInternalGroupTransfer);
        Assert.All(
            result.IncomeExpenseDistribution,
            x => Assert.True(x.IsInternalTransfer));
        Assert.All(
            result.IncomeExpenseDistribution.Where(x => x.RecipientSubdivisionId == 11),
            x => Assert.True(x.IsInternalGroupTransfer));
        Assert.False(result.IncomeExpenseDistribution
            .Single(x => x.RecipientSubdivisionId == 20)
            .IsInternalGroupTransfer);
    }

    [Fact]
    public void Build_AggregatesCalculationByArticleForGroupAndItems()
    {
        var entries = new List<RegisterReportEntry>
        {
            Entry(10, 1, 10, 1, 500m, "Услуги"),
            Entry(11, 1, 10, 1, 300m, "Услуги"),
            Entry(10, 2, 20, 1, 200m, "Материалы"),
            Entry(11, 2, 20, 2, 50m, "Материалы")
        };

        var result = Build(entries);

        var groupServices = Assert.Single(
            result.IncomeExpenseCalculations,
            x => x.SubdivisionId == 2 && x.ArticleId == 10);
        Assert.True(groupServices.IsGroup);
        Assert.Equal(800m, groupServices.IncomeAmount);
        Assert.Equal(800m, groupServices.FinancialResult);

        var groupMaterials = Assert.Single(
            result.IncomeExpenseCalculations,
            x => x.SubdivisionId == 2 && x.ArticleId == 20);
        Assert.Equal(200m, groupMaterials.OwnExpenseAmount);
        Assert.Equal(50m, groupMaterials.IndirectExpenseAmount);
        Assert.Equal(250m, groupMaterials.ExpenseAmount);
        Assert.Equal(-250m, groupMaterials.FinancialResult);
    }

    [Fact]
    public void Build_CalculatesMonthOverMonthChangeAndYearToDateDynamics()
    {
        var entries = new List<RegisterReportEntry>
        {
            Entry(10, 1, 1, 1, 100m, date: new DateOnly(2026, 1, 15)),
            Entry(10, 2, 1, 1, 50m, date: new DateOnly(2026, 1, 20)),
            Entry(10, 1, 1, 1, 200m, date: new DateOnly(2026, 2, 10)),
            Entry(10, 2, 1, 1, 20m, date: new DateOnly(2026, 2, 12))
        };

        var result = Build(entries, month: 2);

        Assert.Equal(2, result.FinancialResultDynamics.Count);
        var january = result.FinancialResultDynamics[0];
        Assert.Equal("2026-01", january.MonthKey);
        Assert.Equal(50m, january.FinancialResult);
        Assert.Null(january.MonthOverMonthChange);
        Assert.Equal(50m, january.YearToDateFinancialResult);

        var february = result.FinancialResultDynamics[1];
        Assert.Equal(180m, february.FinancialResult);
        Assert.Equal(130m, february.MonthOverMonthChange);
        Assert.Equal(230m, february.YearToDateFinancialResult);
    }

    [Fact]
    public void Build_ProducesQualityIssuesForIncompleteCalculationData()
    {
        var entries = new List<RegisterReportEntry>
        {
            Entry(10, 2, 1, 1, 500m),
            Entry(11, 2, 30, 1, 100m),
            Entry(99, 1, 1, 1, 1m)
        };
        var characteristics = new List<SubdivisionCharacteristicDefinition>
        {
            new(1, "Площадь", "м²")
        };
        var characteristicValues = new List<SubdivisionCharacteristicValue>
        {
            new(10, 1)
        };
        var methods = new List<ServiceProvisionReportMethod>
        {
            new(10, 2)
        };
        var pairs = new List<ExpenseDistributionReportPair>
        {
            new(12, "Отделение 4", 11, "Отделение 2", 2)
        };
        var actualServices = new List<ActualServiceReportTotal>
        {
            new(11, "Отделение 2", 1, "Консультация", 10, "Отделение 1", 2m)
        };
        var nodes = new List<OrganizationNode>
        {
            RootGroup,
            SurgeryGroup,
            FirstItem,
            SecondItem,
            new(12, "Отделение 4", false, 2)
        };

        var result = new FinancialReportBuilder().Build(
            2026,
            12,
            entries,
            nodes,
            characteristics,
            characteristicValues,
            actualServices,
            methods,
            pairs);

        var codes = result.QualityControl.Issues.Select(x => x.Code).ToList();
        Assert.Contains("uncovered-expense-without-recipients", codes);
        Assert.Contains("missing-actual-services-for-method", codes);
        Assert.Contains("actual-services-without-provision-document", codes);
        Assert.Contains("distribution-pair-without-transfer", codes);
        Assert.Contains("missing-hierarchy-node", codes);
        Assert.Contains("missing-subdivision-characteristic", codes);
        Assert.True(result.QualityControl.ErrorCount > 0);
        Assert.True(result.QualityControl.WarningCount > 0);
        Assert.NotEmpty(result.QualityControl.Summary);
    }

    private static FinancialReports.Api.Models.FinancialReportsWorkspaceDto Build(
        IReadOnlyList<RegisterReportEntry> entries,
        int month = 12) =>
        new FinancialReportBuilder().Build(
            2026,
            month,
            entries,
            [RootGroup, SurgeryGroup, FirstItem, SecondItem, ExternalGroup, ExternalItem],
            [],
            [],
            [],
            [],
            []);

    private static RegisterReportEntry Entry(
        int subdivisionId,
        int typeId,
        int articleId,
        int kindId,
        decimal amount,
        string articleName = "Статья",
        DateOnly? date = null) =>
        new(
            "IncomeExpensesInput",
            "ДР000001",
            subdivisionId,
            $"Подразделение {subdivisionId}",
            subdivisionId,
            $"Подразделение {subdivisionId}",
            articleId,
            articleName,
            typeId,
            kindId,
            amount,
            date ?? new DateOnly(2026, 12, 10));

    private static RegisterReportEntry Expense(
        int sourceSubdivisionId,
        int recipientSubdivisionId,
        int articleId,
        int kindId,
        decimal amount) =>
        new(
            "ServiceCostCalculationDocument",
            "РС000001",
            recipientSubdivisionId,
            $"Подразделение {recipientSubdivisionId}",
            sourceSubdivisionId,
            $"Подразделение {sourceSubdivisionId}",
            articleId,
            $"Статья {articleId}",
            2,
            kindId,
            amount,
            new DateOnly(2026, 12, 20));
}
