using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.DataAccess;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationHierarchyService
{
    private readonly ServiceCostCalculationsDbContext _dbContext;

    public ServiceCostCalculationHierarchyService(
        ServiceCostCalculationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceCostCalculationHierarchyDto?> GetAsync(
        ulong documentId,
        CancellationToken cancellationToken = default)
    {
        if (!await _dbContext.ServiceCostCalculationDocuments.AnyAsync(
                x => x.Id == documentId,
                cancellationToken))
        {
            return null;
        }

        var entries = await _dbContext.ExpenseDistributionHierarchyRegisterEntries
            .AsNoTracking()
            .Where(x => x.ServiceCostCalculationDocumentId == documentId)
            .ToListAsync(cancellationToken);
        var nodes = entries
            .GroupBy(x => x.SubdivisionId)
            .Select(group => new HierarchyNodeDto
            {
                SubdivisionId = group.Key,
                SubdivisionName = group
                    .OrderByDescending(x => x.Level)
                    .First()
                    .SubdivisionName,
                Level = group.Max(x => x.Level)
            })
            .OrderBy(x => x.Level)
            .ThenBy(x => x.SubdivisionName)
            .ToList();
        var edges = entries
            .Where(x => x.ParentSubdivisionId.HasValue)
            .Select(x => new HierarchyEdgeDto
            {
                ParentSubdivisionId = x.ParentSubdivisionId!.Value,
                ChildSubdivisionId = x.SubdivisionId
            })
            .Distinct()
            .OrderBy(x => x.ParentSubdivisionId)
            .ThenBy(x => x.ChildSubdivisionId)
            .ToList();
        return new ServiceCostCalculationHierarchyDto
        {
            Nodes = nodes,
            Edges = edges
        };
    }
}
