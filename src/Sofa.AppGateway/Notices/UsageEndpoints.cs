using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Sofa.AppGateway.Access;
using Sofa.Contracts.Notices;

namespace Sofa.AppGateway.Notices;

public static class UsageEndpoints
{
    public static RouteGroupBuilder MapUsage(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/usage", GetUsage)
            .WithName("GetUsage")
            .WithSummary("What Sofa counted from the day `from` to the day `to` (UTC, both included), each row a Project, Agent, Runner, vendor, model or, for an Admin, Team with its figures, and their total. A User sees the Runners they own and their Teams'; an Admin every Runner.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return workspace;
    }

    private static async Task<Results<Ok<NamedUsage>, ProblemHttpResult>> GetUsage(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] UsageBreakdown by,
        SignedInWorkspaceUser user,
        NoticesClient notices,
        UsageNames names,
        CancellationToken cancellation)
    {
        var usage = await notices.UsageSeenByAsync(user.WorkspaceId, user.UserId, from, to, by, cancellation);
        return usage.Value is { } counted
            ? TypedResults.Ok(await names.NameAsync(counted, user.WorkspaceId, cancellation))
            : TypedResults.Problem(statusCode: usage.Status, title: usage.Problem);
    }
}
