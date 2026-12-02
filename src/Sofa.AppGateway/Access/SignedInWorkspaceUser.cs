namespace Sofa.AppGateway.Access;

public sealed record SignedInWorkspaceUser(Guid UserId, Guid WorkspaceId, bool IsAdmin)
{
    public static ValueTask<SignedInWorkspaceUser?> BindAsync(HttpContext context) =>
        ValueTask.FromResult(context.Features.Get<SignedInWorkspaceUser>());
}
