using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Identity;
using Sofa.Identity.Data;

namespace Sofa.Identity.Workspaces;

public static class TeamHandler
{
    public static async Task<TeamAnswer> Handle(AddUserToTeam command, IdentityDb db, TimeProvider time, CancellationToken cancellation)
    {
        if (!await db.Teams.AnyAsync(team => team.WorkspaceId == command.WorkspaceId && team.Id == command.TeamId, cancellation))
        {
            return TeamAnswer.Refused(IdentityRefusal.NotFound, "The Workspace has no such Team.");
        }

        if (!await db.WorkspaceUsers.AnyAsync(w => w.WorkspaceId == command.WorkspaceId && w.UserId == command.UserId, cancellation))
        {
            return TeamAnswer.Refused(IdentityRefusal.Invalid, "Only a User of the Workspace can join its Team.");
        }

        if (await db.TeamUsers.AnyAsync(t => t.TeamId == command.TeamId && t.UserId == command.UserId, cancellation))
        {
            return TeamAnswer.Refused(IdentityRefusal.Taken, "They are in the Team already.");
        }

        db.TeamUsers.Add(new TeamUser
        {
            WorkspaceId = command.WorkspaceId, TeamId = command.TeamId, UserId = command.UserId, JoinedAt = time.GetUtcNow(),
        });
        return TeamAnswer.Done;
    }

    public static async Task<TeamAnswer> Handle(RemoveUserFromTeam command, IdentityDb db, CancellationToken cancellation)
    {
        var inTheTeam = await db.TeamUsers.SingleOrDefaultAsync(
            t => t.WorkspaceId == command.WorkspaceId && t.TeamId == command.TeamId && t.UserId == command.UserId, cancellation);
        if (inTheTeam is null)
        {
            return TeamAnswer.Refused(IdentityRefusal.NotFound, "They are not in that Team.");
        }

        db.TeamUsers.Remove(inTheTeam);
        return TeamAnswer.Done;
    }
}
