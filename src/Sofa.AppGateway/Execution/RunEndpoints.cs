using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.Records;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Records;
using Wolverine;

namespace Sofa.AppGateway.Execution;

public static class RunEndpoints
{
    public static RouteGroupBuilder MapRuns(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/runs", GetRuns)
            .WithName("GetRuns")
            .WithSummary("The Workspace's latest Runs, newest first, in any of the states asked for, each with its Work Item, Agent and Runner named and without its Brief.");

        workspace.MapGet("/runs/{runId:guid}", GetRun)
            .WithName("GetRun")
            .WithSummary("A Run: its state and why, its Runner, and the Runs it retries or is retried by, with its Work Item, Agent and Runner named.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapGet("/runs/{runId:guid}/transcript", GetTranscript)
            .WithName("GetTranscript")
            .WithSummary("The Run's Transcript: its messages and tool calls in order, with known secrets scrubbed; `after` skips the lines already read.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapGet("/runs/{runId:guid}/contribution", GetContribution)
            .WithName("GetContribution")
            .WithSummary("The Contribution the Run finished with: its Outcome, its Markdown and its attachments.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapGet("/runs/{runId:guid}/contribution/attachments/{attachmentId:guid}", GetAttachment)
            .WithName("GetAttachment")
            .WithSummary("One file attached to the Run's Contribution, such as a screenshot.")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/runs/{runId:guid}/retry", RetryRun)
            .WithName("RetryRun")
            .WithSummary("Retries a Run that failed, was lost or was refused, as a new Run.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        workspace.MapPost("/runs/{runId:guid}/stop", StopRun)
            .WithName("StopRun")
            .WithSummary("Stops a Run that is waiting or running.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return workspace;
    }

    private static async Task<Ok<List<NamedRun>>> GetRuns(
        [FromQuery] RunState[]? state, SignedInWorkspaceUser user, ExecutionClient execution, RunNames names, CancellationToken cancellation)
    {
        var states = QueryString.Create((state ?? []).Select(s => KeyValuePair.Create("state", (string?)s.ToString())));
        return TypedResults.Ok(await names.NameAsync(await execution.RunsOf(user.WorkspaceId, states, cancellation), user, cancellation));
    }

    private static async Task<Results<Ok<NamedRun>, ProblemHttpResult>> GetRun(
        Guid runId, SignedInWorkspaceUser user, ExecutionClient execution, RunNames names, CancellationToken cancellation) =>
        await execution.RunAsync(user.WorkspaceId, runId, cancellation) is { } run
            ? TypedResults.Ok((await names.NameAsync([run], user, cancellation)).Single())
            : NoSuchRun;

    private static async Task<Results<Ok<Transcript>, ProblemHttpResult>> GetTranscript(
        Guid runId,
        [FromQuery] int? after,
        SignedInWorkspaceUser user,
        ExecutionClient execution,
        RecordsClient records,
        CancellationToken cancellation) =>
        await execution.RunAsync(user.WorkspaceId, runId, cancellation) is null
            ? NoSuchRun
            : TypedResults.Ok(await records.TranscriptOfAsync(user.WorkspaceId, runId, after, cancellation));

    private static async Task<Results<Ok<ContributionDetails>, ProblemHttpResult>> GetContribution(
        Guid runId, SignedInWorkspaceUser user, RecordsClient records, CancellationToken cancellation) =>
        await records.ContributionOfAsync(user.WorkspaceId, runId, cancellation) is { } contribution
            ? TypedResults.Ok(contribution)
            : TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Run has made no Contribution.");

    private static async Task<IResult> GetAttachment(
        Guid runId, Guid attachmentId, SignedInWorkspaceUser user, RecordsClient records, HttpContext http, CancellationToken cancellation)
    {
        if (await records.AttachmentAsync(user.WorkspaceId, runId, attachmentId, cancellation) is not { } attachment)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Contribution has no such attachment.");
        }

        http.Response.RegisterForDispose(attachment.Response);
        http.Response.Headers.XContentTypeOptions = "nosniff";
        http.Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'";
        return TypedResults.Stream(attachment.Content, attachment.ContentType, attachment.DownloadName);
    }

    private static async Task<Results<Ok<RunDetails>, ProblemHttpResult>> RetryRun(
        Guid runId, SignedInWorkspaceUser user, ExecutionClient execution, IMessageBus bus, CancellationToken cancellation) =>
        await AnsweredAsync(new RetryRun(user.WorkspaceId, runId, user.UserId), user, execution, bus, cancellation);

    private static async Task<Results<Ok<RunDetails>, ProblemHttpResult>> StopRun(
        Guid runId, SignedInWorkspaceUser user, ExecutionClient execution, IMessageBus bus, CancellationToken cancellation) =>
        await AnsweredAsync(new StopRun(user.WorkspaceId, runId, user.UserId), user, execution, bus, cancellation);

    private static async Task<Results<Ok<RunDetails>, ProblemHttpResult>> AnsweredAsync(
        object command, SignedInWorkspaceUser user, ExecutionClient execution, IMessageBus bus, CancellationToken cancellation)
    {
        var answer = await bus.InvokeAsync<RunAnswer>(command, cancellation, ExecutionClient.AnswersWithin);
        return answer switch
        {
            { Refusal: RunRefusal.NotFound } => NoSuchRun,
            { Refusal: not null } => TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: answer.Problem),
            _ => TypedResults.Ok((await execution.RunAsync(user.WorkspaceId, answer.RunId!.Value, cancellation))!),
        };
    }

    private static ProblemHttpResult NoSuchRun =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Run.");
}
