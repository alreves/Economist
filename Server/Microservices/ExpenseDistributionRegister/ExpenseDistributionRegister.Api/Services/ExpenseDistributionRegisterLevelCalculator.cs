using ExpenseDistributionRegister.DataAccess.Entities;

namespace ExpenseDistributionRegister.Api.Services;

public static class ExpenseDistributionRegisterLevelCalculator
{
    public static Dictionary<int, int>? Calculate(
        IReadOnlyCollection<ExpenseDistributionRegisterEntry> entries)
    {
        var parents = new Dictionary<int, HashSet<int>>();
        var children = new Dictionary<int, HashSet<int>>();
        foreach (var entry in entries)
        {
            if (!parents.TryGetValue(entry.RecipientSubdivisionId, out var recipientParents))
            {
                recipientParents = [];
                parents[entry.RecipientSubdivisionId] = recipientParents;
            }

            recipientParents.Add(entry.SourceSubdivisionId);
            if (!children.TryGetValue(entry.SourceSubdivisionId, out var sourceChildren))
            {
                sourceChildren = [];
                children[entry.SourceSubdivisionId] = sourceChildren;
            }

            sourceChildren.Add(entry.RecipientSubdivisionId);
            parents.TryAdd(entry.SourceSubdivisionId, []);
        }

        var indegrees = parents.ToDictionary(x => x.Key, x => x.Value.Count);
        var levels = parents.Keys.ToDictionary(x => x, _ => 1);
        var queue = new Queue<int>(
            indegrees
                .Where(x => x.Value == 0)
                .Select(x => x.Key)
                .Order());
        var processed = 0;
        while (queue.Count > 0)
        {
            var sourceId = queue.Dequeue();
            processed += 1;
            foreach (var childId in children.GetValueOrDefault(sourceId) ?? [])
            {
                levels[childId] = Math.Max(levels[childId], levels[sourceId] + 1);
                indegrees[childId] -= 1;
                if (indegrees[childId] == 0)
                {
                    queue.Enqueue(childId);
                }
            }
        }

        return processed == parents.Count ? levels : null;
    }
}
