using Sofa.Execution.Runs;

namespace Sofa.Execution.Diagnostics;

public static class DiagnosticsEndpoints
{
    public static IEndpointRouteBuilder MapDiagnostics(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/diagnostics/run-tokens", IssueRunTokenForAMadeUpRun);
        return endpoints;
    }

    private static async Task<IResult> IssueRunTokenForAMadeUpRun(
        RunTokenAsked asked, IdentityRunTokens runTokens, CancellationToken cancellation)
    {
        var runId = Guid.CreateVersion7();
        return await runTokens.RequestAsync(runId, asked.AgentId, cancellation) switch
        {
            RunTokenOutcome.Issued issued => Results.Ok(new RunTokenForMadeUpRun(runId, asked.AgentId, issued.Token, issued.ValidFor)),
            RunTokenOutcome.Refused refused => Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: refused.Reason),
            _ => throw new InvalidOperationException("A Run token is either issued or refused."),
        };
    }
}
