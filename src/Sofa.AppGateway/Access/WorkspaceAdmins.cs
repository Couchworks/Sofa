using Sofa.AppGateway.Identity;

namespace Sofa.AppGateway.Access;

public sealed class WorkspaceAdmins(IdentityUsers users)
{
    public async Task<bool> IsAdminAsync(Guid userId, Guid workspaceId, CancellationToken cancellation) =>
        await users.ProfileOfAsync(userId, cancellation) is { } profile
        && profile.Workspaces.Any(workspace => workspace.Id == workspaceId && workspace.IsAdmin);
}
