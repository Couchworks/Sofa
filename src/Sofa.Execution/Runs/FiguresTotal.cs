using Sofa.Contracts.Execution;

namespace Sofa.Execution.Runs;

public static class FiguresTotal
{
    public static WorkItemFigures Of(IReadOnlyList<RunFigures?> runs)
    {
        var kept = runs.OfType<RunFigures>().ToList();
        var total = kept.Count == 0
            ? null
            : new RunFigures(
                kept.Sum(f => f.Turns),
                kept.Sum(f => f.DurationMs),
                kept.Sum(f => f.Cost),
                kept.Any(f => f.AtApiPrices),
                kept.SelectMany(f => f.Models)
                    .GroupBy(m => m.Model)
                    .Select(model => new ModelTokens(
                        model.Key, model.Sum(m => m.Input), model.Sum(m => m.Output), model.Sum(m => m.CacheRead), model.Sum(m => m.CacheWritten)))
                    .ToList());
        return new WorkItemFigures(runs.Count, runs.Count - kept.Count, total);
    }
}
