using Sofa.AppGateway.Identity;

namespace Sofa.AppGateway.Access;

public sealed class WorkspaceUserInTheRoute(IdentityUsers users)
{
    public async Task<SignedInWorkspaceUser?> FindAsync(HttpContext context)
    {
        if (SignedInUser.IdOf(context.User) is not { } userId
            || !Guid.TryParse(context.GetRouteValue(WorkspaceAccess.WorkspaceRouteValue) as string, out var workspaceId))
        {
            return null;
        }

        var profile = await users.ProfileOfAsync(userId, context.RequestAborted);
        return profile?.Workspaces.SingleOrDefault(workspace => workspace.Id == workspaceId) is { } workspace
            ? new SignedInWorkspaceUser(userId, workspaceId, workspace.IsAdmin)
            : null;
    }
}
