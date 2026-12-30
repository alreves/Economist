using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Clients;
using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.DataAccess;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationHierarchyService
{
    private const int IncomeTypeId = 1;
    private const int ExpenseTypeId = 2;
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly IRegisterLedgerClient _registerClient;

    public ServiceCostCalculationHierarchyService(
        ServiceCostCalculationsDbContext dbContext,
        IRegisterLedgerClient registerClient)
    {
        _dbContext = dbContext;
        _registerClient = registerClient;
    }

    public async Task<ServiceCostCalculationHierarchyDto?> GetAsync(
        ulong documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await _dbContext.ServiceCostCalculationDocuments
            .AsNoTracking()
            .Where(x => x.Id == documentId)
            .Select(x => new { x.Id, x.PeriodMonth })
            .FirstOrDefaultAsync(cancellationToken);
        if (document is null)
        {
            return null;
        }

        var ledgerEntries = await _registerClient.GetMonthEntriesAsync(
            document.PeriodMonth.Year,
            document.PeriodMonth.Month,
            cancellationToken);

        var entries = await _dbContext.ExpenseDistributionHierarchyRegisterEntries
            .AsNoTracking()
            .Where(x => x.ServiceCostCalculationDocumentId == documentId)
            .ToListAsync(cancellationToken);
        var calculationDocumentType =
            DocumentType.ServiceCostCalculationDocument.ToString();
        var calculationEntries = ledgerEntries
            .Where(x => x.SourceDocumentType == calculationDocumentType
                && x.SourceDocumentId == documentId)
            .ToList();
        var ledgerBySubdivision = ledgerEntries
            .GroupBy(x => x.SubdivisionId)
            .ToDictionary(group => group.Key, group => group.ToList());
        var nodes = entries
            .GroupBy(x => x.SubdivisionId)
            .Select(group => CreateNode(
                group.Key,
                group
                    .OrderByDescending(x => x.Level)
                    .First()
                    .SubdivisionName,
                group.Max(x => x.Level),
                ledgerBySubdivision.GetValueOrDefault(group.Key) ?? [],
                calculationEntries))
            .OrderBy(x => x.Level)
            .ThenBy(x => x.SubdivisionName)
            .ToList();
        var transferAmounts = calculationEntries
            .Where(x => x.SourceSubdivisionId > 0
                && x.SourceSubdivisionId != x.SubdivisionId
                && x.TypeId == ExpenseTypeId
                && x.IncomeExpenseKindId == (int)IncomeExpenseKind.Indirect
                && x.Amount > 0)
            .GroupBy(x => new { x.SourceSubdivisionId, x.SubdivisionId })
            .ToDictionary(
                group => (group.Key.SourceSubdivisionId, group.Key.SubdivisionId),
                group => group.Sum(x => x.Amount));
        var edges = entries
            .Where(x => x.ParentSubdivisionId.HasValue)
            .Select(x => new
            {
                ParentSubdivisionId = x.ParentSubdivisionId!.Value,
                ChildSubdivisionId = x.SubdivisionId
            })
            .Distinct()
            .OrderBy(x => x.ParentSubdivisionId)
            .ThenBy(x => x.ChildSubdivisionId)
            .Select(x => new HierarchyEdgeDto
            {
                ParentSubdivisionId = x.ParentSubdivisionId,
                ChildSubdivisionId = x.ChildSubdivisionId,
                TransferAmount = transferAmounts.GetValueOrDefault(
                    (x.ParentSubdivisionId, x.ChildSubdivisionId))
            })
            .ToList();
        return new ServiceCostCalculationHierarchyDto
        {
            Nodes = nodes,
            Edges = edges
        };
    }

    private static HierarchyNodeDto CreateNode(
        int subdivisionId,
        string subdivisionName,
        int level,
        IReadOnlyList<RegisterLedgerEntry> ledgerEntries,
        IReadOnlyList<RegisterLedgerEntry> calculationEntries)
    {
        var incomeEntries = ledgerEntries
            .Where(x => x.TypeId == IncomeTypeId)
            .ToList();
        var expenseEntries = ledgerEntries
            .Where(x => x.TypeId == ExpenseTypeId)
            .ToList();
        var incomeTotal = incomeEntries.Sum(x => x.Amount);
        var ownExpenseTotal = expenseEntries
            .Where(x => x.IncomeExpenseKindId == (int)IncomeExpenseKind.Own)
            .Sum(x => x.Amount);
        var indirectExpenseTotal = expenseEntries
            .Where(x => x.IncomeExpenseKindId == (int)IncomeExpenseKind.Indirect)
            .Sum(x => x.Amount);
        var expenseTotal = ownExpenseTotal + indirectExpenseTotal;
        var incomingTransfers = MapIndirectTransfers(
            calculationEntries.Where(x => x.SubdivisionId == subdivisionId
                && x.SourceSubdivisionId > 0
                && x.SourceSubdivisionId != x.SubdivisionId
                && x.TypeId == ExpenseTypeId
                && x.IncomeExpenseKindId == (int)IncomeExpenseKind.Indirect
                && x.Amount > 0),
            transfer => (
                transfer.SourceSubdivisionId,
                transfer.SourceSubdivisionName,
                transfer.ArticleId,
                transfer.ArticleName,
                transfer.Amount));
        var outgoingTransfers = MapIndirectTransfers(
            calculationEntries.Where(x => x.SourceSubdivisionId == subdivisionId
                && x.SubdivisionId != subdivisionId
                && x.TypeId == ExpenseTypeId
                && x.IncomeExpenseKindId == (int)IncomeExpenseKind.Indirect
                && x.Amount > 0),
            transfer => (
                transfer.SubdivisionId,
                transfer.SubdivisionName,
                transfer.ArticleId,
                transfer.ArticleName,
                transfer.Amount));
        var incomingIndirectTotal = incomingTransfers.Sum(x => x.Amount);
        var availableExpenseTotal = ownExpenseTotal + incomingIndirectTotal;
        var reversalAmount = Math.Abs(calculationEntries
            .Where(x => x.SubdivisionId == subdivisionId
                && x.SourceSubdivisionId == subdivisionId
                && x.TypeId == ExpenseTypeId
                && x.IncomeExpenseKindId == (int)IncomeExpenseKind.Indirect
                && x.Amount < 0)
            .Sum(x => x.Amount));
        return new HierarchyNodeDto
        {
            SubdivisionId = subdivisionId,
            SubdivisionName = subdivisionName,
            Level = level,
            IncomeTotal = incomeTotal,
            ExpenseTotal = expenseTotal,
            OwnExpenseTotal = ownExpenseTotal,
            IndirectExpenseTotal = indirectExpenseTotal,
            IncomeArticles = MapArticleTotals(incomeEntries),
            ExpenseArticles = MapArticleTotals(expenseEntries),
            IndirectCalculation = new HierarchyIndirectCalculationDto
            {
                IncomeTotal = incomeTotal,
                OwnExpenseTotal = ownExpenseTotal,
                IncomingIndirectTotal = incomingIndirectTotal,
                AvailableExpenseTotal = availableExpenseTotal,
                UncoveredAmount = Math.Max(0, availableExpenseTotal - incomeTotal),
                ReversalAmount = reversalAmount,
                FinancialResult = incomeTotal - expenseTotal,
                IncomingTransfers = incomingTransfers,
                OutgoingTransfers = outgoingTransfers
            }
        };
    }

    private static List<HierarchyArticleTotalDto> MapArticleTotals(
        IReadOnlyList<RegisterLedgerEntry> entries) =>
        entries
            .GroupBy(x => new { x.ArticleId, x.ArticleName })
            .Select(group =>
            {
                var ownAmount = group
                    .Where(x => x.IncomeExpenseKindId == (int)IncomeExpenseKind.Own)
                    .Sum(x => x.Amount);
                var indirectAmount = group
                    .Where(x => x.IncomeExpenseKindId == (int)IncomeExpenseKind.Indirect)
                    .Sum(x => x.Amount);
                return new HierarchyArticleTotalDto
                {
                    ArticleId = group.Key.ArticleId,
                    ArticleName = group.Key.ArticleName,
                    TotalAmount = ownAmount + indirectAmount,
                    OwnAmount = ownAmount,
                    IndirectAmount = indirectAmount
                };
            })
            .OrderByDescending(x => x.TotalAmount)
            .ThenBy(x => x.ArticleName)
            .ToList();

    private static List<HierarchyIndirectTransferDto> MapIndirectTransfers(
        IEnumerable<RegisterLedgerEntry> entries,
        Func<RegisterLedgerEntry, (int RelatedId, string? RelatedName, int ArticleId, string ArticleName, decimal Amount)> map) =>
        entries
            .Select(map)
            .GroupBy(x => new
            {
                x.RelatedId,
                x.RelatedName,
                x.ArticleId,
                x.ArticleName
            })
            .Select(group => new HierarchyIndirectTransferDto
            {
                RelatedSubdivisionId = group.Key.RelatedId,
                RelatedSubdivisionName = group.Key.RelatedName ?? string.Empty,
                ArticleId = group.Key.ArticleId,
                ArticleName = group.Key.ArticleName,
                Amount = group.Sum(x => x.Amount)
            })
            .OrderByDescending(x => x.Amount)
            .ThenBy(x => x.RelatedSubdivisionName)
            .ToList();
}
