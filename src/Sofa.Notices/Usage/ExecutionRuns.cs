using Sofa.Contracts;
using Sofa.Contracts.Execution;

namespace Sofa.Notices.Usage;

public sealed class ExecutionRuns(HttpClient execution)
{
    public static readonly Uri Address = new($"http://{SofaServices.Execution}");

    public async Task<List<RunEnded>> EndedAsync(CancellationToken cancellation) =>
        (await execution.GetFromJsonAsync<List<RunEnded>>("/runs/ended", cancellation))!;
}
