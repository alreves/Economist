using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Clients;
using ServiceCostCalculations.DataAccess;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationCalculator
    : IServiceCostCalculationCalculator
{
    private const int IncomeTypeId = 1;
    private const int ExpenseTypeId = 2;
    private const int ProportionalToIncomeMethodId = 1;
    private const int ProportionalToServiceQuantityMethodId = 2;
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly IRegisterLedgerClient _registerClient;
    private readonly IActualServiceQuantityClient _actualServiceQuantityClient;
    private readonly IServiceProvisionClient _serviceProvisionClient;

    public ServiceCostCalculationCalculator(
        ServiceCostCalculationsDbContext dbContext,
        IRegisterLedgerClient registerClient,
        IActualServiceQuantityClient actualServiceQuantityClient,
        IServiceProvisionClient serviceProvisionClient)
    {
        _dbContext = dbContext;
        _registerClient = registerClient;
        _actualServiceQuantityClient = actualServiceQuantityClient;
        _serviceProvisionClient = serviceProvisionClient;
    }

    public async Task<IReadOnlyList<RegisterDocumentLine>> CalculateAsync(
        ulong documentId,
        DateOnly periodMonth,
        CancellationToken cancellationToken = default)
    {
        var hierarchyEntries = await _dbContext
            .ExpenseDistributionHierarchyRegisterEntries
            .AsNoTracking()
            .Where(x => x.ServiceCostCalculationDocumentId == documentId)
            .ToListAsync(cancellationToken);
        if (hierarchyEntries.Count == 0)
        {
            return [];
        }

        var nodes = hierarchyEntries
            .GroupBy(x => x.SubdivisionId)
            .ToDictionary(
                group => group.Key,
                group =>
                {
                    var last = group.OrderByDescending(x => x.Level).First();
                    return new HierarchyNode(
                        group.Key,
                        last.SubdivisionName,
                        group.Max(x => x.Level));
                });
        var children = hierarchyEntries
            .Where(x => x.ParentSubdivisionId.HasValue)
            .GroupBy(x => x.ParentSubdivisionId!.Value)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(x => x.SubdivisionId)
                    .Distinct()
                    .Order()
                    .ToList());

        var calculationDocumentType =
            DocumentType.ServiceCostCalculationDocument.ToString();
        var registerEntries = await _registerClient.GetMonthEntriesAsync(
            periodMonth.Year,
            periodMonth.Month,
            cancellationToken);
        var serviceMethods = await _serviceProvisionClient.GetMonthMethodsAsync(
            periodMonth.Year,
            periodMonth.Month,
            cancellationToken);
        var methodsByExecutor = serviceMethods
            .GroupBy(x => x.ExecutorSubdivisionId)
            .ToDictionary(group => group.Key, group => group.Last().DistributionMethodId);
        var levelNodes = nodes.Values.Where(x => x.Level >= 1).ToList();
        var needsServiceQuantities =
            methodsByExecutor.Values.Contains(ProportionalToServiceQuantityMethodId)
            || levelNodes.Any(x => !methodsByExecutor.ContainsKey(x.SubdivisionId));
        IReadOnlyList<ActualServiceQuantityTotal> actualServiceQuantities =
            needsServiceQuantities
                ? await _actualServiceQuantityClient.GetMonthTotalsAsync(
                    periodMonth.Year,
                    periodMonth.Month,
                    cancellationToken)
                : [];
        var ledger = registerEntries
            .Where(entry => !(
                entry.SourceDocumentType == calculationDocumentType
                && entry.SourceDocumentId == documentId))
            .Select(entry => new LedgerLine(
                entry.SubdivisionId,
                entry.SubdivisionName,
                entry.ArticleId,
                entry.ArticleName,
                entry.TypeId,
                entry.IncomeExpenseKindId,
                entry.Amount,
                entry.SourceSubdivisionId > 0
                    ? entry.SourceSubdivisionId
                    : entry.SubdivisionId,
                string.IsNullOrWhiteSpace(entry.SourceSubdivisionName)
                    ? entry.SubdivisionName
                    : entry.SourceSubdivisionName,
                false))
            .ToList();

        var levels = levelNodes
            .GroupBy(x => x.Level)
            .OrderBy(x => x.Key);
        foreach (var level in levels)
        {
            foreach (var node in level.OrderBy(x => x.Name))
            {
                var income = ledger
                    .Where(x => x.SubdivisionId == node.SubdivisionId
                        && x.TypeId == IncomeTypeId)
                    .Sum(x => x.Amount);
                var expenses = ledger
                    .Where(x => x.SubdivisionId == node.SubdivisionId
                        && x.TypeId == ExpenseTypeId)
                    .Sum(x => x.Amount);
                var uncovered = expenses - income;
                if (uncovered <= 0
                    || !children.TryGetValue(node.SubdivisionId, out var childIds)
                    || childIds.Count == 0)
                {
                    continue;
                }

                int? methodId = methodsByExecutor.TryGetValue(
                    node.SubdivisionId,
                    out var configuredMethodId)
                        ? configuredMethodId
                        : null;
                var childWeights = BuildChildWeights(
                    node.SubdivisionId,
                    methodId,
                    childIds,
                    ledger,
                    actualServiceQuantities);

                var positiveExpenses = ledger
                    .Where(x => x.SubdivisionId == node.SubdivisionId
                        && x.TypeId == ExpenseTypeId
                        && x.Amount > 0)
                    .GroupBy(x => new { x.ArticleId, x.ArticleName })
                    .Select(group => new
                    {
                        group.Key.ArticleId,
                        group.Key.ArticleName,
                        Amount = group.Sum(x => x.Amount)
                    })
                    .ToList();
                if (positiveExpenses.Count == 0)
                {
                    continue;
                }

                var articleReversals = Allocate(
                    uncovered,
                    positiveExpenses
                        .Select(x => (x.ArticleId, x.Amount))
                        .ToList());
                foreach (var expense in positiveExpenses)
                {
                    if (!articleReversals.TryGetValue(expense.ArticleId, out var reversal)
                        || reversal <= 0)
                    {
                        continue;
                    }

                    ledger.Add(new LedgerLine(
                        node.SubdivisionId,
                        node.Name,
                        expense.ArticleId,
                        expense.ArticleName,
                        ExpenseTypeId,
                        (int)IncomeExpenseKind.Indirect,
                        -reversal,
                        node.SubdivisionId,
                        node.Name,
                        true));

                    var allocations = Allocate(reversal, childWeights);
                    foreach (var allocation in allocations)
                    {
                        if (allocation.Value <= 0)
                        {
                            continue;
                        }

                        var child = nodes[allocation.Key];
                        ledger.Add(new LedgerLine(
                            child.SubdivisionId,
                            child.Name,
                            expense.ArticleId,
                            expense.ArticleName,
                            ExpenseTypeId,
                            (int)IncomeExpenseKind.Indirect,
                            allocation.Value,
                            node.SubdivisionId,
                            node.Name,
                            true));
                    }
                }
            }
        }

        return ledger
            .Where(x => x.Generated)
            .Select(x => new RegisterDocumentLine(
                x.SubdivisionId,
                x.SubdivisionName,
                x.ArticleId,
                x.ArticleName,
                x.TypeId,
                x.Amount,
                x.IncomeExpenseKindId,
                x.SourceSubdivisionId,
                x.SourceSubdivisionName))
            .OrderBy(x => x.SubdivisionId)
            .ThenBy(x => x.ArticleId)
            .ThenBy(x => x.Amount)
            .ToList();
    }

    private static IReadOnlyList<(int Key, decimal Weight)> BuildChildWeights(
        int sourceSubdivisionId,
        int? distributionMethodId,
        IReadOnlyList<int> childIds,
        IReadOnlyList<LedgerLine> ledger,
        IReadOnlyList<ActualServiceQuantityTotal> actualServiceQuantities)
    {
        if (distributionMethodId.HasValue
            && distributionMethodId != ProportionalToIncomeMethodId
            && distributionMethodId != ProportionalToServiceQuantityMethodId)
        {
            throw new InvalidOperationException(
                "Неизвестный способ распределения расходов.");
        }

        if (distributionMethodId is null
            || distributionMethodId == ProportionalToServiceQuantityMethodId)
        {
            var quantityWeights = childIds
                .Select(childId => (
                    childId,
                    Weight: actualServiceQuantities
                        .Where(x => x.SourceSubdivisionId == sourceSubdivisionId
                            && x.RecipientSubdivisionId == childId
                            && x.Quantity > 0)
                        .Sum(x => x.Quantity)))
                .ToList();
            if (quantityWeights.Sum(x => x.Weight) > 0)
            {
                return quantityWeights;
            }
        }

        return childIds
            .Select(childId => (
                childId,
                Weight: Math.Max(
                    0,
                    ledger
                        .Where(x => x.SubdivisionId == childId
                            && x.TypeId == IncomeTypeId)
                        .Sum(x => x.Amount))))
            .ToList();
    }

    private static Dictionary<int, decimal> Allocate(
        decimal total,
        IReadOnlyList<(int Key, decimal Weight)> weights)
    {
        var result = new Dictionary<int, decimal>();
        var totalCents = decimal.ToInt64(decimal.Round(
            total * 100m,
            0,
            MidpointRounding.AwayFromZero));
        if (totalCents <= 0 || weights.Count == 0)
        {
            return result;
        }

        var effectiveWeights = weights
            .Select(item => (
                item.Key,
                Weight: item.Weight > 0 ? item.Weight : 0m))
            .ToList();
        var totalWeight = effectiveWeights.Sum(x => x.Weight);
        if (totalWeight <= 0)
        {
            effectiveWeights = weights
                .Select(item => (item.Key, Weight: 1m))
                .ToList();
            totalWeight = effectiveWeights.Count;
        }

        var parts = effectiveWeights
            .Select((item, index) =>
            {
                var rawCents = item.Weight / totalWeight * totalCents;
                var wholeCents = decimal.ToInt64(decimal.Floor(rawCents));
                return new AllocationPart(
                    item.Key,
                    index,
                    wholeCents,
                    rawCents - wholeCents);
            })
            .ToList();
        var remainder = totalCents - parts.Sum(x => x.Cents);
        foreach (var part in parts
            .OrderByDescending(x => x.Fraction)
            .ThenBy(x => x.Index)
            .Take((int)remainder))
        {
            part.Cents += 1;
        }

        foreach (var part in parts)
        {
            result[part.Key] = part.Cents / 100m;
        }

        return result;
    }

    private sealed record HierarchyNode(int SubdivisionId, string Name, int Level);

    private sealed record LedgerLine(
        int SubdivisionId,
        string SubdivisionName,
        int ArticleId,
        string ArticleName,
        int TypeId,
        int IncomeExpenseKindId,
        decimal Amount,
        int SourceSubdivisionId,
        string SourceSubdivisionName,
        bool Generated = false);

    private sealed class AllocationPart
    {
        public AllocationPart(
            int key,
            int index,
            long cents,
            decimal fraction)
        {
            Key = key;
            Index = index;
            Cents = cents;
            Fraction = fraction;
        }

        public int Key { get; }
        public int Index { get; }
        public long Cents { get; set; }
        public decimal Fraction { get; }
    }
}
