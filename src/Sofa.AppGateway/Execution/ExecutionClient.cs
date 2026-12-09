using System.Net;
using Sofa.AppGateway.Access;
using Sofa.Contracts;
using Sofa.Contracts.Execution;

namespace Sofa.AppGateway.Execution;

public sealed class ExecutionClient(HttpClient execution)
{
    public static readonly Uri Address = new($"http://{SofaServices.Execution}");

    public static readonly TimeSpan AnswersWithin = TimeSpan.FromSeconds(30);

    public async Task<List<RunnerDetails>> RunnersSeenBy(SignedInWorkspaceUser user, CancellationToken cancellation) =>
        (await execution.GetFromJsonAsync<List<RunnerDetails>>(
            $"/workspaces/{user.WorkspaceId}/users/{user.UserId}/runners", cancellation))!;

    public async Task<List<RunnerDetails>> RunnersOf(Guid workspaceId, CancellationToken cancellation) =>
        (await execution.GetFromJsonAsync<List<RunnerDetails>>($"/workspaces/{workspaceId}/runners", cancellation))!;

    public async Task<List<MappedModel>> MappingOf(Guid workspaceId, CancellationToken cancellation) =>
        (await execution.GetFromJsonAsync<List<MappedModel>>($"/workspaces/{workspaceId}/level-mapping", cancellation))!;

    public async Task<List<RunDetails>> RunsOf(Guid workspaceId, QueryString states, CancellationToken cancellation) =>
        (await execution.GetFromJsonAsync<List<RunDetails>>($"/workspaces/{workspaceId}/runs{states}", cancellation))!;

    public async Task<WorkItemFigures> FiguresOf(Guid workspaceId, IEnumerable<Guid> workItemIds, CancellationToken cancellation) =>
        (await execution.GetFromJsonAsync<WorkItemFigures>(
            $"/workspaces/{workspaceId}/figures{QueryString.Create(workItemIds.Select(id => KeyValuePair.Create("workItemId", (string?)id.ToString())))}",
            cancellation))!;

    public async Task<RunDetails?> RunAsync(Guid workspaceId, Guid runId, CancellationToken cancellation)
    {
        using var response = await execution.GetAsync($"/workspaces/{workspaceId}/runs/{runId}", cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RunDetails>(cancellation);
    }
}
