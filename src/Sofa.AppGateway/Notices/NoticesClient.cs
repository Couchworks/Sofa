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
}
