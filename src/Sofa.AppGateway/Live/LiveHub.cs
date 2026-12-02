using Microsoft.AspNetCore.SignalR;
using Sofa.AppGateway.Access;

namespace Sofa.AppGateway.Live;

public sealed class LiveHub : Hub
{
    public const string Path = "/live";

    public override async Task OnConnectedAsync()
    {
        if (Context.GetHttpContext()?.Features.Get<SignedInWorkspaceUser>() is not { } user)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, LiveGroups.OfTheWorkspace(user.WorkspaceId));
        await Groups.AddToGroupAsync(Context.ConnectionId, LiveGroups.OfTheUser(user.WorkspaceId, user.UserId));
        if (user.IsAdmin)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, LiveGroups.OfTheAdmins(user.WorkspaceId));
        }

        await base.OnConnectedAsync();
    }
}
