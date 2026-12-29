using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Clients;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationHierarchyBuilder
    : IServiceCostCalculationHierarchyBuilder
{
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly IExpenseDistributionRegisterClient _registerClient;

    public ServiceCostCalculationHierarchyBuilder(
        ServiceCostCalculationsDbContext dbContext,
        IExpenseDistributionRegisterClient registerClient)
    {
        _dbContext = dbContext;
        _registerClient = registerClient;
    }

    public async Task BuildAsync(
        ServiceCostCalculationDocument document,
        CancellationToken cancellationToken = default)
    {
        var pairs = await _registerClient.GetMonthPairsAsync(
            document.PeriodMonth.Year,
            document.PeriodMonth.Month,
            cancellationToken);
        var graph = BuildGraph(pairs);

        var existing = await _dbContext.ExpenseDistributionHierarchyRegisterEntries
            .Where(x => x.ServiceCostCalculationDocumentId == document.Id)
            .ToListAsync(cancellationToken);
        _dbContext.ExpenseDistributionHierarchyRegisterEntries.RemoveRange(existing);

        foreach (var node in graph.Nodes)
        {
            if (node.Parents.Count == 0)
            {
                _dbContext.ExpenseDistributionHierarchyRegisterEntries.Add(
                    CreateEntry(document, null, node, 0));
                continue;
            }

            foreach (var parentId in node.Parents.Order())
            {
                var parent = graph.NodesById[parentId];
                _dbContext.ExpenseDistributionHierarchyRegisterEntries.Add(
                    CreateEntry(document, parent, node, node.Level));
            }
        }
    }

    private static Graph BuildGraph(IReadOnlyList<ExpenseDistributionPair> pairs)
    {
        var nodesById = new Dictionary<int, GraphNode>();
        foreach (var pair in pairs)
        {
            if (pair.SourceSubdivisionId <= 0
                || pair.RecipientSubdivisionId <= 0
                || string.IsNullOrWhiteSpace(pair.SourceSubdivisionName)
                || string.IsNullOrWhiteSpace(pair.RecipientSubdivisionName))
            {
                throw new InvalidOperationException(
                    "Регистр распределения расходов содержит некорректную пару подразделений.");
            }

            GetOrAddNode(nodesById, pair.SourceSubdivisionId, pair.SourceSubdivisionName);
            var child = GetOrAddNode(
                nodesById,
                pair.RecipientSubdivisionId,
                pair.RecipientSubdivisionName);
            if (child.Parents.Add(pair.SourceSubdivisionId))
            {
                nodesById[pair.SourceSubdivisionId].Children.Add(
                    pair.RecipientSubdivisionId);
            }
        }

        var indegrees = nodesById.ToDictionary(
            x => x.Key,
            x => x.Value.Parents.Count);
        var queue = new Queue<int>(
            indegrees
                .Where(x => x.Value == 0)
                .Select(x => x.Key)
                .Order());
        foreach (var node in nodesById.Values)
        {
            node.Level = 0;
        }

        var processed = 0;
        while (queue.Count > 0)
        {
            var nodeId = queue.Dequeue();
            processed += 1;
            var node = nodesById[nodeId];
            foreach (var childId in node.Children.Order())
            {
                var child = nodesById[childId];
                child.Level = Math.Max(child.Level, node.Level + 1);
                indegrees[childId] -= 1;
                if (indegrees[childId] == 0)
                {
                    queue.Enqueue(childId);
                }
            }
        }

        if (processed != nodesById.Count)
        {
            throw new InvalidOperationException(
                "Иерархия распределения расходов содержит цикл.");
        }

        return new Graph(nodesById);
    }

    private static GraphNode GetOrAddNode(
        IDictionary<int, GraphNode> nodes,
        int id,
        string name)
    {
        if (nodes.TryGetValue(id, out var node))
        {
            return node;
        }

        node = new GraphNode(id, name);
        nodes[id] = node;
        return node;
    }

    private static ExpenseDistributionHierarchyRegisterEntry CreateEntry(
        ServiceCostCalculationDocument document,
        GraphNode? parent,
        GraphNode node,
        int level) => new()
    {
        ServiceCostCalculationDocumentId = document.Id,
        ServiceCostCalculationDocument = document,
        PeriodMonth = document.PeriodMonth,
        ParentSubdivisionId = parent?.Id,
        ParentSubdivisionName = parent?.Name,
        SubdivisionId = node.Id,
        SubdivisionName = node.Name,
        Level = level
    };

    private sealed class GraphNode
    {
        public GraphNode(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public int Id { get; }

        public string Name { get; }

        public HashSet<int> Parents { get; } = [];

        public HashSet<int> Children { get; } = [];

        public int Level { get; set; }
    }

    private sealed class Graph
    {
        public Graph(Dictionary<int, GraphNode> nodesById)
        {
            NodesById = nodesById;
            Nodes = nodesById.Values
                .OrderBy(x => x.Level)
                .ThenBy(x => x.Name)
                .ToList();
        }

        public Dictionary<int, GraphNode> NodesById { get; }

        public IReadOnlyList<GraphNode> Nodes { get; }
    }
}
