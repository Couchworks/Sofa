using Sofa.Contracts;
using Sofa.Contracts.Execution;

namespace Sofa.Notices.Usage;

public sealed class ExecutionRunners(HttpClient execution)
{
    public static readonly Uri Address = new($"http://{SofaServices.Execution}");

    public async Task<List<RunnerDetails>> RunnersOfAsync(Guid workspaceId, CancellationToken cancellation) =>
        (await execution.GetFromJsonAsync<List<RunnerDetails>>($"/workspaces/{workspaceId}/runners", cancellation))!;
}
