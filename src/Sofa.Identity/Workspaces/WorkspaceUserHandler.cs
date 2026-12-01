using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Identity;
using Sofa.Identity.Data;
using Sofa.Identity.GitHub;
using Sofa.Identity.Users;

namespace Sofa.Identity.Workspaces;

public static class WorkspaceUserHandler
{
    public static async Task<UserAnswer> Handle(
        AddUserByGitHubLogin command, IdentityDb db, ConnectionsGitHub connections, TimeProvider time, CancellationToken cancellation)
    {
        var login = command.GitHubLogin.Trim().TrimStart('@');
        if (!GitHubLogins.IsLogin(login))
        {
            return UserAnswer.Refused(IdentityRefusal.Invalid, $"'{command.GitHubLogin}' is not a GitHub login.");
        }

        if (!await db.Workspaces.AnyAsync(workspace => workspace.Id == command.WorkspaceId, cancellation))
        {
            return UserAnswer.Refused(IdentityRefusal.NotFound, "No such Workspace.");
        }

        var (account, gitHubAnswered) = await connections.AccountOfLoginAsync(login, cancellation);
        if (account is null)
        {
            return gitHubAnswered
                ? UserAnswer.Refused(IdentityRefusal.Invalid, $"GitHub has no person with the login {command.GitHubLogin}.")
                : UserAnswer.Refused(IdentityRefusal.GitHubDidNotAnswer, "GitHub didn't say whose that login is. Try again in a while.");
        }

        var now = time.GetUtcNow();
        var user = await db.Users.SingleOrDefaultAsync(u => u.GitHubAccountId == account.Id, cancellation);
        if (user is null)
        {
            user = new User { Name = account.Login, GitHubAccountId = account.Id, GitHubLogin = account.Login, CreatedAt = now };
            db.Users.Add(user);
        }
        else if (await db.WorkspaceUsers.AnyAsync(w => w.WorkspaceId == command.WorkspaceId && w.UserId == user.Id, cancellation))
        {
            return UserAnswer.Refused(IdentityRefusal.Taken, $"{command.GitHubLogin} already belongs to this Workspace.");
        }

        db.WorkspaceUsers.Add(new WorkspaceUser { WorkspaceId = command.WorkspaceId, UserId = user.Id, IsAdmin = false, JoinedAt = now });
        var teams = await db.Teams.Where(team => team.WorkspaceId == command.WorkspaceId).ToListAsync(cancellation);
        if (TheWorkspacesTeam.Of(teams) is { } team)
        {
            db.TeamUsers.Add(new TeamUser { WorkspaceId = command.WorkspaceId, TeamId = team.Id, UserId = user.Id, JoinedAt = now });
        }

        return UserAnswer.Done(new UserAdded(user.Id, user.GitHubLogin!));
    }
}
