using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Identity;
using Sofa.Identity.Data;

namespace Sofa.Identity.Workspaces;

public static class TeamEndpoints
{
    public static IEndpointRouteBuilder MapTeams(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/users", UsersOf);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/users/by-github-account/{accountId:long}", HolderOfGitHubAccount);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/teams", TeamsOf);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/team", TheWorkspacesTeamOf);
        return endpoints;
    }

    private static async Task<List<WorkspaceUserSummary>> UsersOf(Guid workspaceId, IdentityDb db, CancellationToken cancellation) =>
        await (
            from workspaceUser in db.WorkspaceUsers
            join user in db.Users on workspaceUser.UserId equals user.Id
            where workspaceUser.WorkspaceId == workspaceId
            orderby user.Name
            select new WorkspaceUserSummary(user.Id, user.Name, user.Email, user.GitHubLogin, workspaceUser.IsAdmin))
            .ToListAsync(cancellation);

    private static async Task<IResult> HolderOfGitHubAccount(
        Guid workspaceId, long accountId, IdentityDb db, CancellationToken cancellation)
    {
        var holder = await (
            from workspaceUser in db.WorkspaceUsers
            join user in db.Users on workspaceUser.UserId equals user.Id
            where workspaceUser.WorkspaceId == workspaceId && user.GitHubAccountId == accountId
            select new GitHubAccountHolder(user.Id, user.Name))
            .SingleOrDefaultAsync(cancellation);
        return holder is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No User of the Workspace holds that GitHub account.")
            : Results.Ok(holder);
    }

    private static async Task<IResult> TheWorkspacesTeamOf(Guid workspaceId, IdentityDb db, CancellationToken cancellation) =>
        TheWorkspacesTeam.Of(await db.Teams.AsNoTracking().Where(team => team.WorkspaceId == workspaceId).ToListAsync(cancellation)) is { } team
            ? Results.Ok(new TeamSummary(team.Id, team.Name))
            : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no Team.");

    private static async Task<List<WorkspaceTeam>> TeamsOf(Guid workspaceId, IdentityDb db, CancellationToken cancellation)
    {
        var teams = await db.Teams
            .Where(team => team.WorkspaceId == workspaceId)
            .OrderBy(team => team.CreatedAt).ThenBy(team => team.Id)
            .ToListAsync(cancellation);
        var usersOfTheTeams = await (
            from teamUser in db.TeamUsers
            join user in db.Users on teamUser.UserId equals user.Id
            where teamUser.WorkspaceId == workspaceId
            orderby user.Name
            select new { teamUser.TeamId, User = new TeamUserSummary(user.Id, user.Name, user.GitHubLogin) })
            .ToListAsync(cancellation);

        return teams
            .Select(team => new WorkspaceTeam(team.Id, team.Name,
                usersOfTheTeams.Where(inTeam => inTeam.TeamId == team.Id).Select(inTeam => inTeam.User).ToList()))
            .ToList();
    }
}
