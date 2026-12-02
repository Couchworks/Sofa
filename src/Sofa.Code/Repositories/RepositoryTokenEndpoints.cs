using Microsoft.EntityFrameworkCore;
using Sofa.Code.Bindings;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Contracts.Code;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Code.Repositories;

public static class RepositoryTokenEndpoints
{
    public static IEndpointRouteBuilder MapRepositoryTokens(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/runs/{runId:guid}/repository-token", IssueForARun);
        return endpoints;
    }

    private static async Task<IResult> IssueForARun(
        Guid runId,
        RepositoryTokenAsked request,
        IDbContextOutbox<CodeDb> outbox,
        ConnectionsTokens connections,
        FlowBindings flow,
        TimeProvider time,
        ILogger<RepositoryTokenAsked> logger,
        CancellationToken cancellation)
    {
        var db = outbox.DbContext;
        var asking = RepositoryTokenRules.Judge(request);
        if (asking is RepositoryTokenAsking.Refused refusedToAsk)
        {
            return Refused(refusedToAsk);
        }

        var allowed = (RepositoryTokenAsking.Allowed)asking;

        var granted = await db.Grants.FindAsync([runId], cancellation);
        var binding = await db.Bindings.SingleOrDefaultAsync(
            b => b.ProjectId == request.ProjectId && b.WorkspaceId == request.WorkspaceId, cancellation);
        if (binding is null && await flow.CurrentAsync(request.WorkspaceId, request.ProjectId, cancellation) is { } bound)
        {
            binding = await KeptBindings.KeepAsync(bound, db, logger, cancellation);
        }

        if (RepositoryTokenRules.RefusalIssuing(granted, binding) is { } refused)
        {
            return Refused(refused);
        }

        var issued = await connections.IssueAsync(
            binding!.ConnectionId, SandboxAccess.NamesInTheirAccount(binding.Repositories), allowed.Access.Permissions, cancellation);
        if (issued.Token is not { } token)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: $"Connections gave no token for {string.Join(", ", binding.Repositories)}: {issued.Problem}");
        }

        var grant = RepositoryTokenRules.Grant(runId, request, allowed, granted, binding, time.GetUtcNow(), token.ExpiresAt);
        if (granted is null)
        {
            db.Grants.Add(grant);
        }

        await outbox.SaveChangesAndFlushMessagesAsync(cancellation);

        var answer = RepositoryTokenRules.TokenOf(grant, binding.Repositories, allowed.Access, token.Token);
        logger.LogInformation("Run {RunId} may {Access} in {Repositories}{Branch}, until {ExpiresAt}",
            runId, answer.Access, string.Join(", ", answer.Repositories),
            answer.PushesTo is null ? "" : $", pushing {string.Join(", ", (answer.AlsoPushesTo ?? []).Prepend(answer.PushesTo))}", answer.ExpiresAt);
        return Results.Ok(answer);
    }

    private static IResult Refused(RepositoryTokenAsking.Refused refused) =>
        Results.Problem(title: refused.Why, statusCode: refused.Refusal switch
        {
            RepositoryTokenRefusal.RunEnded => StatusCodes.Status409Conflict,
            RepositoryTokenRefusal.NoRepositories => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status422UnprocessableEntity,
        });
}
