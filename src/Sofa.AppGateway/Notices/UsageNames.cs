using Sofa.AppGateway.Execution;
using Sofa.AppGateway.Flow;
using Sofa.AppGateway.Identity;
using Sofa.Contracts.Notices;

namespace Sofa.AppGateway.Notices;

public sealed class UsageNames(FlowClient flow, ExecutionClient execution, IdentityUsers identity)
{
    public const string PersonalRunners = "Personal Runners";
    public const string NoLongerKnown = "No longer known";

    public async Task<NamedUsage> NameAsync(UsageReport usage, Guid workspaceId, CancellationToken cancellation)
    {
        var names = await NamesAsync(usage.By, workspaceId, cancellation);
        return new NamedUsage(usage.From, usage.To, usage.By,
            [.. usage.Rows.Select(row => new NamedUsageRow(row.Id, row.Name ?? NameOf(row.Id, names), row.Figures))], usage.Total);
    }

    private static string NameOf(Guid? id, IReadOnlyDictionary<Guid, string> names) =>
        id is { } known ? names.GetValueOrDefault(known, NoLongerKnown) : PersonalRunners;

    private async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(UsageBreakdown by, Guid workspaceId, CancellationToken cancellation) =>
        by switch
        {
            UsageBreakdown.Project => (await flow.ProjectsOf(workspaceId, cancellation)).ToDictionary(project => project.Id, project => project.Key),
            UsageBreakdown.Agent => await AgentNamesAsync(workspaceId, cancellation),
            UsageBreakdown.Runner => (await execution.RunnersOf(workspaceId, cancellation)).ToDictionary(runner => runner.Id, runner => runner.Name),
            UsageBreakdown.Vendor or UsageBreakdown.Model => new Dictionary<Guid, string>(),
            _ => (await identity.TeamsOfAsync(workspaceId, cancellation)).ToDictionary(team => team.Id, team => team.Name),
        };

    private async Task<IReadOnlyDictionary<Guid, string>> AgentNamesAsync(Guid workspaceId, CancellationToken cancellation)
    {
        var names = new Dictionary<Guid, string>();
        foreach (var summary in await flow.ProjectsOf(workspaceId, cancellation))
        {
            foreach (var agent in (await flow.ProjectAsync(workspaceId, summary.Key, cancellation))?.Agents ?? [])
            {
                names[agent.Id] = $"{agent.Name} · {summary.Key}";
            }
        }

        return names;
    }
}
