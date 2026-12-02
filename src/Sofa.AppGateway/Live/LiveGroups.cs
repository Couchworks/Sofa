namespace Sofa.AppGateway.Live;

public static class LiveGroups
{
    public static string OfTheWorkspace(Guid workspaceId) => $"workspace:{workspaceId}";

    public static string OfTheUser(Guid workspaceId, Guid userId) => $"workspace:{workspaceId}:user:{userId}";

    public static string OfTheAdmins(Guid workspaceId) => $"workspace:{workspaceId}:admins";
}
