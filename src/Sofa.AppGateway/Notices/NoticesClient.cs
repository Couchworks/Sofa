using Sofa.AppGateway.Connections;
using Sofa.Contracts;
using Sofa.Contracts.Notices;

namespace Sofa.AppGateway.Notices;

public sealed class NoticesClient(HttpClient notices)
{
    public static readonly Uri Address = new($"http://{SofaServices.Notices}");

    public async Task<List<InboxItemSummary>> InboxOfAsync(Guid workspaceId, Guid userId, CancellationToken cancellation) =>
        (await notices.GetFromJsonAsync<List<InboxItemSummary>>($"/workspaces/{workspaceId}/inbox/users/{userId}", cancellation))!;

    public async Task<List<InboxItemSummary>> AdminsInboxAsync(Guid workspaceId, CancellationToken cancellation) =>
        (await notices.GetFromJsonAsync<List<InboxItemSummary>>($"/workspaces/{workspaceId}/inbox/admins", cancellation))!;

    public async Task<List<RunnerBudgetSummary>> BudgetsAsync(Guid workspaceId, CancellationToken cancellation) =>
        (await notices.GetFromJsonAsync<List<RunnerBudgetSummary>>($"/workspaces/{workspaceId}/runners/budgets", cancellation))!;

    public async Task<ServiceAnswer<UsageReport>> UsageSeenByAsync(
        Guid workspaceId, Guid userId, DateOnly from, DateOnly to, UsageBreakdown by, CancellationToken cancellation)
    {
        using var response = await notices.GetAsync(
            $"/workspaces/{workspaceId}/users/{userId}/usage?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&by={by}", cancellation);
        return await ServiceAnswer<UsageReport>.ReadAsync(response, cancellation);
    }
}
