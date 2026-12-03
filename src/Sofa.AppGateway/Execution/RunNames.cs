using Sofa.AppGateway.Access;
using Sofa.AppGateway.Flow;
using Sofa.Contracts.Execution;

namespace Sofa.AppGateway.Execution;

public sealed class RunNames(FlowClient flow, ExecutionClient execution)
{
    public async Task<List<NamedRun>> NameAsync(IReadOnlyList<RunDetails> runs, SignedInWorkspaceUser user, CancellationToken cancellation)
    {
        var workItems = (await flow.WorkItemsOfTheWorkspaceAsync(user.WorkspaceId, QueryString.Empty, cancellation)).ToDictionary(w => w.Id);
        var agents = new Dictionary<Guid, string>();
        foreach (var projectKey in workItems.Values.Select(w => w.ProjectKey).Distinct())
        {
            if (await flow.ProjectAsync(user.WorkspaceId, projectKey, cancellation) is { } project)
            {
                foreach (var agent in project.Agents)
                {
                    agents[agent.Id] = agent.Name;
                }
            }
        }

        var runners = (await execution.RunnersSeenBy(user, cancellation)).ToDictionary(r => r.Id, r => r.Name);
        return [.. runs.Select(run => new NamedRun(
            run,
            workItems.GetValueOrDefault(run.WorkItemId)?.Key,
            workItems.GetValueOrDefault(run.WorkItemId)?.ProjectKey,
            agents.GetValueOrDefault(run.AgentId),
            run.RunnerId is { } runnerId ? runners.GetValueOrDefault(runnerId) : null))];
    }
}
