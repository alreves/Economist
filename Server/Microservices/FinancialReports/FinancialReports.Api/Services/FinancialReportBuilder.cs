using System.Globalization;
using FinancialReports.Api.Clients;
using FinancialReports.Api.Models;

namespace FinancialReports.Api.Services;

public sealed class FinancialReportBuilder
{
    private const int IncomeTypeId = 1;
    private const int ExpenseTypeId = 2;
    private const int OwnKindId = 1;
    private const int IndirectKindId = 2;
    private const int ServiceQuantityDistributionMethodId = 2;
    private const string ErrorSeverity = "error";
    private const string WarningSeverity = "warning";

    public FinancialReportsWorkspaceDto Build(
        int year,
        int month,
        IReadOnlyList<RegisterReportEntry> yearEntries,
        IReadOnlyList<OrganizationNode> organizationNodes,
        IReadOnlyList<SubdivisionCharacteristicDefinition> characteristics,
        IReadOnlyList<SubdivisionCharacteristicValue> characteristicValues,
        IReadOnlyList<ActualServiceReportTotal> actualServices,
        IReadOnlyList<ServiceProvisionReportMethod> serviceProvisionMethods,
        IReadOnlyList<ExpenseDistributionReportPair> distributionPairs) =>
        BuildCore(
            new DateOnly(year, month, 1),
            new DateOnly(year, month, 1).AddMonths(1).AddDays(-1),
            new DateOnly(year, 1, 1),
            new DateOnly(year, month, 1),
            yearEntries,
            organizationNodes,
            characteristics,
            characteristicValues,
            actualServices,
            serviceProvisionMethods,
            distributionPairs);

    public FinancialReportsWorkspaceDto BuildPeriod(
        DateOnly from,
        DateOnly to,
        IReadOnlyList<RegisterReportEntry> entries,
        IReadOnlyList<OrganizationNode> organizationNodes,
        IReadOnlyList<SubdivisionCharacteristicDefinition> characteristics,
        IReadOnlyList<SubdivisionCharacteristicValue> characteristicValues,
        IReadOnlyList<ActualServiceReportTotal> actualServices,
        IReadOnlyList<ServiceProvisionReportMethod> serviceProvisionMethods,
        IReadOnlyList<ExpenseDistributionReportPair> distributionPairs)
    {
        var periodFrom = from;
        var periodTo = to;
        if (periodTo < periodFrom)
        {
            throw new ArgumentException("Дата окончания периода не может быть раньше даты начала.");
        }

        return BuildCore(
            periodFrom,
            periodTo,
            periodFrom,
            periodTo,
            entries,
            organizationNodes,
            characteristics,
            characteristicValues,
            actualServices,
            serviceProvisionMethods,
            distributionPairs);
    }

    private static FinancialReportsWorkspaceDto BuildCore(
        DateOnly reportFrom,
        DateOnly reportTo,
        DateOnly dynamicsFrom,
        DateOnly dynamicsTo,
        IReadOnlyList<RegisterReportEntry> allEntries,
        IReadOnlyList<OrganizationNode> organizationNodes,
        IReadOnlyList<SubdivisionCharacteristicDefinition> characteristics,
        IReadOnlyList<SubdivisionCharacteristicValue> characteristicValues,
        IReadOnlyList<ActualServiceReportTotal> actualServices,
        IReadOnlyList<ServiceProvisionReportMethod> serviceProvisionMethods,
        IReadOnlyList<ExpenseDistributionReportPair> distributionPairs)
    {
        var selectedEnd = reportTo.AddDays(1);
        var periodEnd = reportTo;
        var selectedEntries = allEntries
            .Where(x => x.OperationDate >= reportFrom && x.OperationDate < selectedEnd)
            .ToList();
        var hierarchy = Hierarchy.Create(organizationNodes, selectedEntries, actualServices, distributionPairs);
        var directMetrics = BuildDirectMetrics(hierarchy, selectedEntries);
        var rollupMetrics = BuildRollupMetrics(hierarchy, directMetrics);
        var financialResults = BuildFinancialResults(hierarchy, directMetrics, rollupMetrics);
        var distributionRows = BuildDistributionRows(hierarchy, selectedEntries);
        var calculationRows = BuildCalculationRows(hierarchy, selectedEntries);
        var dynamicsRows = BuildDynamicsRows(
            dynamicsFrom.Year,
            dynamicsFrom.Month,
            dynamicsTo.Year,
            dynamicsTo.Month,
            allEntries);
        var transferRows = BuildTransferRows(hierarchy, selectedEntries);
        var actualServiceRows = BuildActualServiceRows(hierarchy, actualServices);
        var summary = BuildSummary(
            directMetrics,
            hierarchy,
            transferRows,
            actualServiceRows);
        var qualityControl = BuildQualityControl(
            periodEnd,
            hierarchy,
            directMetrics,
            selectedEntries,
            characteristics,
            characteristicValues,
            actualServiceRows,
            serviceProvisionMethods,
            distributionPairs,
            transferRows);

        return new FinancialReportsWorkspaceDto
        {
            Year = reportFrom.Year,
            Month = reportFrom.Month,
            PeriodStart = reportFrom,
            PeriodEnd = periodEnd,
            Summary = summary,
            FinancialResults = financialResults,
            IncomeExpenseDistribution = distributionRows,
            IncomeExpenseCalculations = calculationRows,
            FinancialResultDynamics = dynamicsRows,
            SubdivisionTransfers = transferRows,
            ActualServices = actualServiceRows,
            QualityControl = qualityControl
        };
    }

    private static Dictionary<int, Metric> BuildDirectMetrics(
        Hierarchy hierarchy,
        IEnumerable<RegisterReportEntry> entries)
    {
        var metrics = hierarchy.Nodes.ToDictionary(node => node.Key, _ => new Metric());
        foreach (var entry in entries)
        {
            if (!metrics.TryGetValue(entry.SubdivisionId, out var metric))
            {
                continue;
            }

            metric.AddEntry(entry);
        }

        return metrics;
    }

    private static Dictionary<int, Metric> BuildRollupMetrics(
        Hierarchy hierarchy,
        IReadOnlyDictionary<int, Metric> directMetrics)
    {
        var result = new Dictionary<int, Metric>();
        var visiting = new HashSet<int>();

        Metric Resolve(TreeNode node)
        {
            if (result.TryGetValue(node.Id, out var cached))
            {
                return cached;
            }

            if (!visiting.Add(node.Id))
            {
                return new Metric();
            }

            var aggregate = directMetrics[node.Id].Clone();
            foreach (var child in node.Children)
            {
                aggregate.Add(Resolve(child));
            }

            visiting.Remove(node.Id);
            result[node.Id] = aggregate;
            return aggregate;
        }

        foreach (var node in hierarchy.OrderedNodes)
        {
            Resolve(node);
        }

        return result;
    }

    private static List<FinancialResultReportRowDto> BuildFinancialResults(
        Hierarchy hierarchy,
        IReadOnlyDictionary<int, Metric> directMetrics,
        IReadOnlyDictionary<int, Metric> rollupMetrics)
    {
        return hierarchy.OrderedNodes
            .Select(node =>
            {
                var metric = node.IsFolder
                    ? rollupMetrics[node.Id]
                    : directMetrics[node.Id];
                return new FinancialResultReportRowDto
                {
                    SubdivisionId = node.Id,
                    SubdivisionName = node.Name,
                    IsGroup = node.IsFolder,
                    ParentId = node.ParentId,
                    Level = node.Level,
                    IncomeAmount = metric.Income,
                    OwnExpenseAmount = metric.OwnExpense,
                    IndirectExpenseAmount = metric.IndirectExpense,
                    ExpenseAmount = metric.Expense,
                    FinancialResult = metric.FinancialResult,
                    ProfitabilityPercent = CalculateProfitability(
                        metric.Income,
                        metric.FinancialResult)
                };
            })
            .ToList();
    }

    private static List<FinancialDistributionReportRowDto> BuildDistributionRows(
        Hierarchy hierarchy,
        IReadOnlyList<RegisterReportEntry> entries)
    {
        return entries
            .Select(entry =>
            {
                var sourceId = entry.SourceSubdivisionId > 0
                    ? entry.SourceSubdivisionId
                    : entry.SubdivisionId;
                var sourceName = entry.SourceSubdivisionId > 0
                    ? entry.SourceSubdivisionName ?? string.Empty
                    : entry.SubdivisionName;
                if (string.IsNullOrWhiteSpace(sourceName))
                {
                    sourceName = hierarchy.ResolveName(sourceId);
                }

                var sourceGroupId = hierarchy.FindGroupId(sourceId);
                var recipientGroupId = hierarchy.FindGroupId(entry.SubdivisionId);
                var isInternalTransfer = entry.SourceSubdivisionId > 0
                    && entry.SourceSubdivisionId != entry.SubdivisionId;
                return new FinancialDistributionReportRowDto
                {
                    OperationDate = entry.OperationDate,
                    SourceDocumentType = entry.SourceDocumentType,
                    SourceDocumentTypeName = GetDocumentTypeName(
                        entry.SourceDocumentType,
                        entry.TypeId),
                    SourceDocumentNumber = entry.SourceDocumentNumber,
                    SourceSubdivisionId = sourceId,
                    SourceSubdivisionName = sourceName,
                    SourceGroupName = hierarchy.ResolveGroupName(sourceGroupId),
                    RecipientSubdivisionId = entry.SubdivisionId,
                    RecipientSubdivisionName = hierarchy.ResolveName(
                        entry.SubdivisionId,
                        entry.SubdivisionName),
                    RecipientGroupName = hierarchy.ResolveGroupName(recipientGroupId),
                    ArticleId = entry.ArticleId,
                    ArticleName = entry.ArticleName,
                    TypeId = entry.TypeId,
                    TypeName = GetTypeName(entry.TypeId),
                    IncomeExpenseKindId = entry.IncomeExpenseKindId,
                    IncomeExpenseKindName = GetKindName(entry.IncomeExpenseKindId),
                    Amount = entry.Amount,
                    IsInternalTransfer = isInternalTransfer,
                    IsInternalGroupTransfer = isInternalTransfer
                        && sourceGroupId.HasValue
                        && sourceGroupId == recipientGroupId
                };
            })
            .OrderByDescending(x => x.OperationDate)
            .ThenBy(x => x.RecipientSubdivisionName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.ArticleName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.SourceDocumentNumber, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<FinancialCalculationReportRowDto> BuildCalculationRows(
        Hierarchy hierarchy,
        IReadOnlyList<RegisterReportEntry> entries)
    {
        var directArticles = hierarchy.Nodes.ToDictionary(
            node => node.Key,
            _ => new Dictionary<ArticleKey, Metric>());
        foreach (var entry in entries)
        {
            if (!directArticles.TryGetValue(entry.SubdivisionId, out var articles))
            {
                continue;
            }

            var key = new ArticleKey(entry.ArticleId, entry.ArticleName);
            if (!articles.TryGetValue(key, out var metric))
            {
                metric = new Metric();
                articles[key] = metric;
            }

            metric.AddEntry(entry);
        }

        var rollupArticles = new Dictionary<int, Dictionary<ArticleKey, Metric>>();
        var visiting = new HashSet<int>();

        Dictionary<ArticleKey, Metric> ResolveArticles(TreeNode node)
        {
            if (rollupArticles.TryGetValue(node.Id, out var cached))
            {
                return cached;
            }

            if (!visiting.Add(node.Id))
            {
                return [];
            }

            var aggregate = CloneArticles(directArticles[node.Id]);
            foreach (var child in node.Children)
            {
                foreach (var (key, metric) in ResolveArticles(child))
                {
                    if (!aggregate.TryGetValue(key, out var target))
                    {
                        target = new Metric();
                        aggregate[key] = target;
                    }

                    target.Add(metric);
                }
            }

            visiting.Remove(node.Id);
            rollupArticles[node.Id] = aggregate;
            return aggregate;
        }

        var rows = new List<FinancialCalculationReportRowDto>();
        foreach (var node in hierarchy.OrderedNodes)
        {
            var articles = node.IsFolder
                ? ResolveArticles(node)
                : directArticles[node.Id];
            foreach (var pair in articles
                .OrderBy(x => x.Key.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.Key.Id))
            {
                var metric = pair.Value;
                rows.Add(new FinancialCalculationReportRowDto
                {
                    SubdivisionId = node.Id,
                    SubdivisionName = node.Name,
                    IsGroup = node.IsFolder,
                    ParentId = node.ParentId,
                    Level = node.Level,
                    ArticleId = pair.Key.Id,
                    ArticleName = pair.Key.Name,
                    IncomeAmount = metric.Income,
                    OwnExpenseAmount = metric.OwnExpense,
                    IndirectExpenseAmount = metric.IndirectExpense,
                    ExpenseAmount = metric.Expense,
                    FinancialResult = metric.FinancialResult
                });
            }
        }

        return rows;
    }

    private static List<FinancialResultDynamicsRowDto> BuildDynamicsRows(
        int fromYear,
        int fromMonth,
        int toYear,
        int toMonth,
        IReadOnlyList<RegisterReportEntry> entries)
    {
        var rows = new List<FinancialResultDynamicsRowDto>();
        var yearToDate = 0m;
        decimal? previousResult = null;
        var month = new DateOnly(fromYear, fromMonth, 1);
        var finalMonth = new DateOnly(toYear, toMonth, 1);
        while (month <= finalMonth)
        {
            var metric = new Metric();
            foreach (var entry in entries.Where(
                x => x.OperationDate.Year == month.Year
                    && x.OperationDate.Month == month.Month))
            {
                metric.AddEntry(entry);
            }

            yearToDate += metric.FinancialResult;
            rows.Add(new FinancialResultDynamicsRowDto
            {
                Year = month.Year,
                Month = month.Month,
                MonthKey = $"{month.Year.ToString("D4", CultureInfo.InvariantCulture)}-"
                    + month.Month.ToString("D2", CultureInfo.InvariantCulture),
                IncomeAmount = metric.Income,
                OwnExpenseAmount = metric.OwnExpense,
                IndirectExpenseAmount = metric.IndirectExpense,
                ExpenseAmount = metric.Expense,
                FinancialResult = metric.FinancialResult,
                MonthOverMonthChange = previousResult.HasValue
                    ? metric.FinancialResult - previousResult.Value
                    : null,
                YearToDateFinancialResult = yearToDate,
                ProfitabilityPercent = CalculateProfitability(
                    metric.Income,
                    metric.FinancialResult)
            });
            previousResult = metric.FinancialResult;
            month = month.AddMonths(1);
        }

        return rows;
    }

    private static List<SubdivisionTransferReportRowDto> BuildTransferRows(
        Hierarchy hierarchy,
        IReadOnlyList<RegisterReportEntry> entries)
    {
        return entries
            .Where(x => x.TypeId == ExpenseTypeId
                && x.IncomeExpenseKindId == IndirectKindId
                && x.Amount > 0
                && x.SourceSubdivisionId > 0
                && x.SourceSubdivisionId != x.SubdivisionId)
            .GroupBy(x => new
            {
                x.SourceSubdivisionId,
                x.SubdivisionId,
                x.ArticleId
            })
            .Select(group =>
            {
                var sourceGroupId = hierarchy.FindGroupId(group.Key.SourceSubdivisionId);
                var recipientGroupId = hierarchy.FindGroupId(group.Key.SubdivisionId);
                var first = group.First();
                return new SubdivisionTransferReportRowDto
                {
                    SourceSubdivisionId = group.Key.SourceSubdivisionId,
                    SourceSubdivisionName = hierarchy.ResolveName(
                        group.Key.SourceSubdivisionId,
                        first.SourceSubdivisionName),
                    SourceGroupId = sourceGroupId,
                    SourceGroupName = hierarchy.ResolveGroupName(sourceGroupId),
                    RecipientSubdivisionId = group.Key.SubdivisionId,
                    RecipientSubdivisionName = hierarchy.ResolveName(
                        group.Key.SubdivisionId,
                        first.SubdivisionName),
                    RecipientGroupId = recipientGroupId,
                    RecipientGroupName = hierarchy.ResolveGroupName(recipientGroupId),
                    ArticleId = group.Key.ArticleId,
                    ArticleName = group.First().ArticleName,
                    Amount = group.Sum(x => x.Amount),
                    IsInternalGroupTransfer = sourceGroupId.HasValue
                        && sourceGroupId == recipientGroupId
                };
            })
            .OrderByDescending(x => x.Amount)
            .ThenBy(x => x.SourceSubdivisionName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.RecipientSubdivisionName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static List<ActualServiceReportRowDto> BuildActualServiceRows(
        Hierarchy hierarchy,
        IReadOnlyList<ActualServiceReportTotal> actualServices)
    {
        return actualServices
            .Select(item =>
            {
                var sourceGroupId = hierarchy.FindGroupId(item.SourceSubdivisionId);
                var recipientGroupId = hierarchy.FindGroupId(item.RecipientSubdivisionId);
                return new ActualServiceReportRowDto
                {
                    SourceSubdivisionId = item.SourceSubdivisionId,
                    SourceSubdivisionName = hierarchy.ResolveName(
                        item.SourceSubdivisionId,
                        item.SourceSubdivisionName),
                    SourceGroupId = sourceGroupId,
                    SourceGroupName = hierarchy.ResolveGroupName(sourceGroupId),
                    RecipientSubdivisionId = item.RecipientSubdivisionId,
                    RecipientSubdivisionName = hierarchy.ResolveName(
                        item.RecipientSubdivisionId,
                        item.RecipientSubdivisionName),
                    RecipientGroupId = recipientGroupId,
                    RecipientGroupName = hierarchy.ResolveGroupName(recipientGroupId),
                    ProvidedServiceId = item.ProvidedServiceId,
                    ProvidedServiceName = item.ProvidedServiceName,
                    Quantity = item.Quantity,
                    IsInternalGroupTransfer = sourceGroupId.HasValue
                        && sourceGroupId == recipientGroupId
                };
            })
            .OrderBy(x => x.SourceSubdivisionName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.RecipientSubdivisionName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.ProvidedServiceName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static FinancialReportSummaryDto BuildSummary(
        IReadOnlyDictionary<int, Metric> directMetrics,
        Hierarchy hierarchy,
        IReadOnlyList<SubdivisionTransferReportRowDto> transfers,
        IReadOnlyList<ActualServiceReportRowDto> actualServices)
    {
        var total = new Metric();
        foreach (var metric in directMetrics.Values)
        {
            total.Add(metric);
        }

        var internalTransferAmount = transfers
            .Where(x => x.IsInternalGroupTransfer)
            .Sum(x => x.Amount);
        return new FinancialReportSummaryDto
        {
            IncomeAmount = total.Income,
            OwnExpenseAmount = total.OwnExpense,
            IndirectExpenseAmount = total.IndirectExpense,
            ExpenseAmount = total.Expense,
            FinancialResult = total.FinancialResult,
            ProfitabilityPercent = CalculateProfitability(total.Income, total.FinancialResult),
            TransferAmount = transfers.Sum(x => x.Amount),
            InternalGroupTransferAmount = internalTransferAmount,
            ExternalTransferAmount = transfers
                .Where(x => !x.IsInternalGroupTransfer)
                .Sum(x => x.Amount),
            ActualServiceQuantity = actualServices.Sum(x => x.Quantity)
        };
    }

    private static QualityControlReportDto BuildQualityControl(
        DateOnly periodEnd,
        Hierarchy hierarchy,
        IReadOnlyDictionary<int, Metric> directMetrics,
        IReadOnlyList<RegisterReportEntry> entries,
        IReadOnlyList<SubdivisionCharacteristicDefinition> characteristics,
        IReadOnlyList<SubdivisionCharacteristicValue> characteristicValues,
        IReadOnlyList<ActualServiceReportRowDto> actualServices,
        IReadOnlyList<ServiceProvisionReportMethod> serviceProvisionMethods,
        IReadOnlyList<ExpenseDistributionReportPair> distributionPairs,
        IReadOnlyList<SubdivisionTransferReportRowDto> transfers)
    {
        var issues = new List<QualityControlIssueDto>();
        var transferKeys = transfers
            .Select(x => (x.SourceSubdivisionId, x.RecipientSubdivisionId))
            .ToHashSet();
        var distributionKeys = distributionPairs
            .Select(x => (x.SourceSubdivisionId, x.RecipientSubdivisionId))
            .ToHashSet();

        foreach (var node in hierarchy.OrderedNodes.Where(x => !x.IsFolder))
        {
            var metric = directMetrics[node.Id];
            var uncovered = metric.Expense - metric.Income;
            var hasRecipients = distributionPairs.Any(x =>
                x.SourceSubdivisionId == node.Id
                && x.RecipientSubdivisionId != node.Id);
            if (uncovered > 0 && !hasRecipients)
            {
                issues.Add(Issue(
                    "uncovered-expense-without-recipients",
                    "Непокрытые расходы без получателей",
                    ErrorSeverity,
                    node,
                    "Расходы превышают доходы, но в иерархии нет подразделений-получателей распределения.",
                    uncovered));
            }
        }

        var actualSourceIds = actualServices
            .Select(x => x.SourceSubdivisionId)
            .ToHashSet();
        var provisionExecutorIds = serviceProvisionMethods
            .Select(x => x.ExecutorSubdivisionId)
            .ToHashSet();
        foreach (var method in serviceProvisionMethods
            .Where(x => x.DistributionMethodId == ServiceQuantityDistributionMethodId)
            .GroupBy(x => x.ExecutorSubdivisionId)
            .Select(group => group.Key))
        {
            if (actualSourceIds.Contains(method))
            {
                continue;
            }

            var node = hierarchy.FindNode(method);
            issues.Add(Issue(
                "missing-actual-services-for-method",
                "Нет фактических услуг для выбранного способа",
                WarningSeverity,
                node,
                "Выбран способ распределения по количеству услуг, но фактические услуги за месяц не зарегистрированы. Расчёт будет использовать резервное распределение.",
                null));
        }

        foreach (var sourceId in actualSourceIds.Where(x => !provisionExecutorIds.Contains(x)))
        {
            var source = actualServices.First(x => x.SourceSubdivisionId == sourceId);
            issues.Add(new QualityControlIssueDto
            {
                Code = "actual-services-without-provision-document",
                Title = "Фактические услуги без документа оказания",
                Severity = WarningSeverity,
                SubdivisionId = sourceId,
                SubdivisionName = source.SourceSubdivisionName,
                Message = "Фактические услуги есть, но документ «Оказание услуг подразделениям» не найден. Расчёт будет использовать фактический объём услуг."
            });
        }

        foreach (var pair in distributionPairs
            .GroupBy(x => (x.SourceSubdivisionId, x.RecipientSubdivisionId))
            .Select(group => group.First()))
        {
            if (!transferKeys.Contains((pair.SourceSubdivisionId, pair.RecipientSubdivisionId)))
            {
                issues.Add(new QualityControlIssueDto
                {
                    Code = "distribution-pair-without-transfer",
                    Title = "Связь без перенесённых расходов",
                    Severity = WarningSeverity,
                    SubdivisionId = pair.SourceSubdivisionId,
                    SubdivisionName = hierarchy.ResolveName(
                        pair.SourceSubdivisionId,
                        pair.SourceSubdivisionName),
                    Message = $"Для связи «{hierarchy.ResolveName(pair.SourceSubdivisionId, pair.SourceSubdivisionName)} → {hierarchy.ResolveName(pair.RecipientSubdivisionId, pair.RecipientSubdivisionName)}» в регистре доходов и расходов нет косвенного переноса."
                });
            }

            if (!pair.Level.HasValue)
            {
                issues.Add(new QualityControlIssueDto
                {
                    Code = "missing-distribution-level",
                    Title = "Не определён уровень иерархии",
                    Severity = WarningSeverity,
                    SubdivisionId = pair.RecipientSubdivisionId,
                    SubdivisionName = hierarchy.ResolveName(
                        pair.RecipientSubdivisionId,
                        pair.RecipientSubdivisionName),
                    Message = "В регистре распределения расходов для связи не указан уровень подразделения."
                });
            }
        }

        foreach (var transfer in transfers)
        {
            if (distributionKeys.Contains((transfer.SourceSubdivisionId, transfer.RecipientSubdivisionId)))
            {
                continue;
            }

            issues.Add(new QualityControlIssueDto
            {
                Code = "transfer-without-distribution-link",
                Title = "Перенос без связи в иерархии",
                Severity = WarningSeverity,
                SubdivisionId = transfer.RecipientSubdivisionId,
                SubdivisionName = transfer.RecipientSubdivisionName,
                Message = $"Перенос расходов от «{transfer.SourceSubdivisionName}» не подтверждён регистром распределения расходов.",
                Amount = transfer.Amount
            });
        }

        var referencedNodes = entries
            .Where(x => x.SubdivisionId > 0 || x.SourceSubdivisionId > 0)
            .SelectMany(x => x.SourceSubdivisionId > 0
                ? new[] { x.SubdivisionId, x.SourceSubdivisionId }
                : new[] { x.SubdivisionId })
            .Concat(actualServices.SelectMany(x => new[]
            {
                x.SourceSubdivisionId,
                x.RecipientSubdivisionId
            }))
            .Concat(distributionPairs.SelectMany(x => new[]
            {
                x.SourceSubdivisionId,
                x.RecipientSubdivisionId
            }))
            .Where(x => x > 0)
            .Distinct();
        foreach (var subdivisionId in referencedNodes.Where(x => !hierarchy.ContainsOriginalNode(x)))
        {
            var node = hierarchy.FindNode(subdivisionId);
            issues.Add(new QualityControlIssueDto
            {
                Code = "missing-hierarchy-node",
                Title = "Не найден узел иерархии",
                Severity = ErrorSeverity,
                SubdivisionId = subdivisionId,
                SubdivisionName = node?.Name ?? string.Empty,
                Message = $"Подразделение №{subdivisionId} используется в расчётных данных, но отсутствует в текущей иерархии организаций."
            });
        }

        if (characteristics.Count > 0)
        {
            var filledValues = characteristicValues
                .Select(x => (x.SubdivisionId, x.CharacteristicId))
                .ToHashSet();
            foreach (var subdivision in hierarchy.OrderedNodes
                .Where(x => !x.IsFolder && hierarchy.ContainsOriginalNode(x.Id)))
            {
                foreach (var characteristic in characteristics
                    .Where(x => !filledValues.Contains((subdivision.Id, x.Id))))
                {
                    var unit = string.IsNullOrWhiteSpace(characteristic.Unit)
                        ? string.Empty
                        : $" ({characteristic.Unit})";
                    issues.Add(new QualityControlIssueDto
                    {
                        Code = "missing-subdivision-characteristic",
                        Title = "Не заполнена характеристика подразделения",
                        Severity = WarningSeverity,
                        SubdivisionId = subdivision.Id,
                        SubdivisionName = subdivision.Name,
                        Message = $"На {periodEnd.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)} не установлено значение характеристики «{characteristic.Name}»{unit}."
                    });
                }
            }
        }

        var sortedIssues = issues
            .OrderByDescending(x => x.Severity == ErrorSeverity)
            .ThenBy(x => x.Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.SubdivisionName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.Message, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var summary = sortedIssues
            .GroupBy(x => x.Code)
            .Select(group => new QualityControlSummaryRowDto
            {
                Code = group.Key,
                Title = group.First().Title,
                Severity = group.First().Severity,
                Count = group.Count(),
                Amount = group.Sum(x => x.Amount ?? 0m)
            })
            .OrderByDescending(x => x.Severity == ErrorSeverity)
            .ThenByDescending(x => x.Count)
            .ThenBy(x => x.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        return new QualityControlReportDto
        {
            ErrorCount = sortedIssues.Count(x => x.Severity == ErrorSeverity),
            WarningCount = sortedIssues.Count(x => x.Severity == WarningSeverity),
            Summary = summary,
            Issues = sortedIssues
        };
    }

    private static QualityControlIssueDto Issue(
        string code,
        string title,
        string severity,
        TreeNode? node,
        string message,
        decimal? amount) => new()
        {
            Code = code,
            Title = title,
            Severity = severity,
            SubdivisionId = node?.Id,
            SubdivisionName = node?.Name ?? string.Empty,
            Message = message,
            Amount = amount
        };

    private static Dictionary<ArticleKey, Metric> CloneArticles(
        IReadOnlyDictionary<ArticleKey, Metric> source) =>
        source.ToDictionary(pair => pair.Key, pair => pair.Value.Clone());

    private static decimal? CalculateProfitability(decimal income, decimal financialResult) =>
        income > 0
            ? Math.Round(
                financialResult / income * 100m,
                2,
                MidpointRounding.AwayFromZero)
            : null;

    private static string GetTypeName(int typeId) => typeId switch
    {
        IncomeTypeId => "Доход",
        ExpenseTypeId => "Расход",
        _ => $"Тип {typeId}"
    };

    private static string GetKindName(int kindId) => kindId switch
    {
        OwnKindId => "Собственные",
        IndirectKindId => "Косвенные",
        _ => $"Вид {kindId}"
    };

    private static string GetDocumentTypeName(string rawType, int lineTypeId)
    {
        if (!Enum.TryParse<DocumentType>(rawType, ignoreCase: false, out var documentType))
        {
            return rawType;
        }

        return documentType switch
        {
            DocumentType.IncomeExpensesInput =>
                lineTypeId == IncomeTypeId ? "Ввод дохода" : "Ввод расхода",
            DocumentType.ConditionallyFixedExpense => "Условно-постоянный расход",
            DocumentType.ServiceCostCalculationDocument => "Расчёт стоимости услуг",
            _ => documentType.ToString()
        };
    }

    private sealed class Metric
    {
        public decimal Income { get; private set; }

        public decimal OwnExpense { get; private set; }

        public decimal IndirectExpense { get; private set; }

        public decimal Expense { get; private set; }

        public decimal FinancialResult => Income - Expense;

        public void AddEntry(RegisterReportEntry entry)
        {
            if (entry.TypeId == IncomeTypeId)
            {
                Income += entry.Amount;
                return;
            }

            if (entry.TypeId != ExpenseTypeId)
            {
                return;
            }

            Expense += entry.Amount;
            if (entry.IncomeExpenseKindId == OwnKindId)
            {
                OwnExpense += entry.Amount;
            }
            else if (entry.IncomeExpenseKindId == IndirectKindId)
            {
                IndirectExpense += entry.Amount;
            }
        }

        public void Add(Metric other)
        {
            Income += other.Income;
            OwnExpense += other.OwnExpense;
            IndirectExpense += other.IndirectExpense;
            Expense += other.Expense;
        }

        public Metric Clone() => new()
        {
            Income = Income,
            OwnExpense = OwnExpense,
            IndirectExpense = IndirectExpense,
            Expense = Expense
        };
    }

    private readonly record struct ArticleKey(int Id, string Name);

    private sealed class TreeNode
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;

        public bool IsFolder { get; init; }

        public int? ParentId { get; init; }

        public TreeNode? Parent { get; set; }

        public int Level { get; set; } = 1;

        public List<TreeNode> Children { get; } = [];
    }

    private sealed class Hierarchy
    {
        private readonly Dictionary<int, TreeNode> _nodes;
        private readonly HashSet<int> _originalNodeIds;

        private Hierarchy(
            Dictionary<int, TreeNode> nodes,
            HashSet<int> originalNodeIds,
            IReadOnlyList<TreeNode> orderedNodes)
        {
            _nodes = nodes;
            _originalNodeIds = originalNodeIds;
            OrderedNodes = orderedNodes;
        }

        public IReadOnlyDictionary<int, TreeNode> Nodes => _nodes;

        public IReadOnlyList<TreeNode> OrderedNodes { get; }

        public static Hierarchy Create(
            IReadOnlyList<OrganizationNode> organizationNodes,
            IReadOnlyList<RegisterReportEntry> entries,
            IReadOnlyList<ActualServiceReportTotal> actualServices,
            IReadOnlyList<ExpenseDistributionReportPair> distributionPairs)
        {
            var sourceNodes = new Dictionary<int, TreeNode>();
            foreach (var organizationNode in organizationNodes)
            {
                sourceNodes[organizationNode.Id] = new TreeNode
                {
                    Id = organizationNode.Id,
                    Name = organizationNode.Name,
                    IsFolder = organizationNode.IsFolder,
                    ParentId = organizationNode.ParentId
                };
            }

            var originalIds = sourceNodes.Keys.ToHashSet();
            var referenced = entries
                .SelectMany(entry => new[]
                {
                    (Id: entry.SubdivisionId, Name: entry.SubdivisionName),
                    (Id: entry.SourceSubdivisionId, Name: entry.SourceSubdivisionName ?? string.Empty)
                })
                .Concat(actualServices.SelectMany(item => new[]
                {
                    (Id: item.SourceSubdivisionId, Name: item.SourceSubdivisionName),
                    (Id: item.RecipientSubdivisionId, Name: item.RecipientSubdivisionName)
                }))
                .Concat(distributionPairs.SelectMany(item => new[]
                {
                    (Id: item.SourceSubdivisionId, Name: item.SourceSubdivisionName),
                    (Id: item.RecipientSubdivisionId, Name: item.RecipientSubdivisionName)
                }))
                .Where(item => item.Id > 0 && !sourceNodes.ContainsKey(item.Id))
                .GroupBy(item => item.Id)
                .ToDictionary(
                    group => group.Key,
                    group => group.FirstOrDefault().Name);

            foreach (var referencedNode in referenced)
            {
                sourceNodes[referencedNode.Key] = new TreeNode
                {
                    Id = referencedNode.Key,
                    Name = string.IsNullOrWhiteSpace(referencedNode.Value)
                        ? $"Подразделение №{referencedNode.Key}"
                        : referencedNode.Value,
                    IsFolder = false,
                    ParentId = null
                };
            }

            foreach (var node in sourceNodes.Values)
            {
                if (node.ParentId.HasValue
                    && node.ParentId != node.Id
                    && sourceNodes.TryGetValue(node.ParentId.Value, out var parent))
                {
                    node.Parent = parent;
                    parent.Children.Add(node);
                }
            }

            var roots = OrderNodes(sourceNodes.Values
                .Where(node => node.Parent is null))
                .ToList();
            foreach (var node in sourceNodes.Values)
            {
                node.Children.Sort(OrderNode);
            }

            var ordered = new List<TreeNode>();
            var visited = new HashSet<int>();

            void Visit(TreeNode node, int level, HashSet<int> path)
            {
                if (!visited.Add(node.Id) || !path.Add(node.Id))
                {
                    return;
                }

                node.Level = level;
                ordered.Add(node);
                foreach (var child in node.Children)
                {
                    Visit(child, level + 1, path);
                }

                path.Remove(node.Id);
            }

            foreach (var root in roots)
            {
                Visit(root, 1, []);
            }

            foreach (var orphan in OrderNodes(sourceNodes.Values
                .Where(node => !visited.Contains(node.Id)))
                .ToList())
            {
                orphan.Parent = null;
                orphan.Children.Clear();
                Visit(orphan, 1, []);
            }

            return new Hierarchy(sourceNodes, originalIds, ordered);
        }

        public bool ContainsOriginalNode(int subdivisionId) =>
            _originalNodeIds.Contains(subdivisionId);

        public TreeNode? FindNode(int subdivisionId) =>
            _nodes.GetValueOrDefault(subdivisionId);

        public string ResolveName(int subdivisionId, string? preferredName = null)
        {
            if (!string.IsNullOrWhiteSpace(preferredName))
            {
                return preferredName;
            }

            return _nodes.TryGetValue(subdivisionId, out var node)
                ? node.Name
                : $"Подразделение №{subdivisionId}";
        }

        public int? FindGroupId(int subdivisionId)
        {
            if (!_nodes.TryGetValue(subdivisionId, out var node))
            {
                return null;
            }

            if (node.IsFolder)
            {
                return node.Id;
            }

            var visited = new HashSet<int>();
            var current = node.Parent;
            while (current is not null && visited.Add(current.Id))
            {
                if (current.IsFolder)
                {
                    return current.Id;
                }

                current = current.Parent;
            }

            return null;
        }

        public string ResolveGroupName(int? groupId) =>
            groupId.HasValue && _nodes.TryGetValue(groupId.Value, out var group)
                ? group.Name
                : string.Empty;

        private static int OrderNode(TreeNode left, TreeNode right)
        {
            var folderComparison = right.IsFolder.CompareTo(left.IsFolder);
            if (folderComparison != 0)
            {
                return folderComparison;
            }

            var nameComparison = string.Compare(
                left.Name,
                right.Name,
                CultureInfo.CurrentCulture,
                CompareOptions.IgnoreCase);
            return nameComparison != 0
                ? nameComparison
                : left.Id.CompareTo(right.Id);
        }

        private static IEnumerable<TreeNode> OrderNodes(IEnumerable<TreeNode> nodes) =>
            nodes.OrderBy(node => node.IsFolder ? 0 : 1)
                .ThenBy(node => node.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(node => node.Id);
    }
}
