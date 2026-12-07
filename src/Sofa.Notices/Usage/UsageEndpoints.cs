using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Notices;
using Sofa.Notices.Data;

namespace Sofa.Notices.Usage;

public static class UsageEndpoints
{
    public static IEndpointRouteBuilder MapUsage(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/users/{userId:guid}/usage", UsageSeenBy);
        return endpoints;
    }

    private static async Task<IResult> UsageSeenBy(
        Guid workspaceId,
        Guid userId,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] UsageBreakdown by,
        NoticesDb db,
        IdentityTeams identity,
        ExecutionRunners execution,
        CancellationToken cancellation)
    {
        if (UsageRules.ProblemWith(from, to) is { } problem)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: problem);
        }

        var standing = await identity.StandingOfAsync(userId, workspaceId, cancellation);
        if (!UsageRules.MayBreakDownBy(by, standing))
        {
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Only an Admin breaks Usage down by Team.");
        }

        var keptBy = UsageRules.KeptBy(by);
        var days = await db.UsageDays.AsNoTracking()
            .Where(d => d.WorkspaceId == workspaceId && d.KeptBy == keptBy && d.Day >= from && d.Day <= to)
            .ToListAsync(cancellation);
        var owners = keptBy == UsageBreakdown.Runner
            ? (await execution.RunnersOfAsync(workspaceId, cancellation)).ToDictionary(runner => runner.Id, runner => runner.Owner)
            : [];
        return Results.Ok(UsageRules.ReportOf(from, to, by, days, owners, userId, standing));
    }
}
