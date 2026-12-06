using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.Identity;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.AppGateway.Flow;

public static class WorkItemEndpoints
{
    public static RouteGroupBuilder MapWorkItems(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/work-items", WorkItemsOfTheWorkspace)
            .WithName("GetWorkItemsOfTheWorkspace")
            .WithSummary("The Workspace's Work Items across its Projects, newest first, filtered by any of their states, Phases and Projects and by who delegated them.");

        workspace.MapGet("/projects/{key}/work-items", WorkItemsOf)
            .WithName("GetWorkItems")
            .WithSummary("The Project's Work Items, newest first, each with its Request and its delegating User.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapGet("/projects/{key}/work-items/{workItemKey}", GetWorkItem)
            .WithName("GetWorkItem")
            .WithSummary("A Work Item: where it is in the Flow and what it waits for, its Track, Runs, Phase ends, Questions and pull request.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/phases/{phase}/approval", ApprovePhase)
            .WithName("ApprovePhase")
            .WithSummary("Approves the Phase waiting at its Approve Gate, so the Work Item goes on, or marks a Phase left Unverified as looked at. Approving a plan accepts its proposals but those held back, which wait in the Inbox.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/phases/{phase}/sending-back", SendPhaseBack)
            .WithName("SendPhaseBack")
            .WithSummary("Sends the Phase waiting at its Approve Gate back with a comment: a new Run of it reads the comment.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/pull-request/resolution", ResolveConflict)
            .WithName("ResolveConflict")
            .WithSummary("Starts a Run of Implement that merges the main branch into the Work Item's branch, resolves the conflict and pushes.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/preview/retry", RetryThePreview)
            .WithName("RetryThePreview")
            .WithSummary("Waits again for the Preview of the root's head, once its Preview failed or none came in time.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/preview/going-on-without", GoOnWithoutAPreview)
            .WithName("GoOnWithoutAPreview")
            .WithSummary("Runs the Showcaser on the code alone, once the root's Preview failed or none came in time; its guide says no Preview was seen.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/validation/accept", AcceptWorkItem)
            .WithName("AcceptWorkItem")
            .WithSummary("Accepts the root's work at the head it was judged at: under Gated it queues its merge into the main branch, and a root merged Unverified is marked Accepted.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapDelete("/projects/{key}/work-items/{workItemKey}/validation/accept", WithdrawAccept)
            .WithName("WithdrawAccept")
            .WithSummary("Withdraws the root's Accept until its merge starts: under Gated it waits for Validation again.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/corrections", FileACorrection)
            .WithName("FileACorrection")
            .WithSummary("Files a Correction of a root waiting for its Validation or done: a new issue in its Request's Repository saying what to change and which checks of its guide failed, carrying the Project's label, delegated by this User and Blocked by the Request it corrects. A Gated root keeps waiting.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/blocks", AddABlock)
            .WithName("AddABlock")
            .WithSummary("Makes the root Blocked by another Request of its Project, named by its root's key: its Implement waits for that one to reach Validate, starts from its Integration branch, and never merges before it. A Block that would close a cycle is refused.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapDelete("/projects/{key}/work-items/{workItemKey}/blocks/{blockingKey}", RemoveABlock)
            .WithName("RemoveABlock")
            .WithSummary("Removes another Request's Block on the root; a root waiting for it checks the Requests still blocking it.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPut("/projects/{key}/work-items/{workItemKey}/validation/mode", ChooseValidationMode)
            .WithName("ChooseValidationMode")
            .WithSummary("Overrides the Project's Validation mode for this root's Request, or follows the Project's again with no mode; a root waiting in Validate follows it at once.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/runs/{runId:guid}/going-on-without", GoOnWithoutRun)
            .WithName("GoOnWithoutRun")
            .WithSummary("Goes on without a Panel's Run gone wrong that the Work Item waits on, while at least two of the Panel's Runs finished.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/review/one-more-round", GrantOneMoreFixRound)
            .WithName("GrantOneMoreFixRound")
            .WithSummary("Gives a Review past its fix round limit one more fix round: Implement makes the fixes still open, and the Review runs again.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/review/leaving-as-is", LeaveFixesAsIs)
            .WithName("LeaveFixesAsIs")
            .WithSummary("Leaves a Review past its fix round limit as is: its fixes still open become follow-ups, filed as new issues, and the Work Item waits for its pull request.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPut("/projects/{key}/work-items/{workItemKey}/track", ChangeTrack)
            .WithName("ChangeTrack")
            .WithSummary("Puts the Work Item on another Track; it applies to the Phases still ahead of it, and Triage no longer picks one.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/questions/{questionId:guid}/answer", AnswerQuestion)
            .WithName("AnswerQuestion")
            .WithSummary("Answers a Question a Run asked; a new Run of its Phase reads the answer.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return workspace;
    }

    private static async Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> GetWorkItem(
        string key, string workItemKey, SignedInWorkspaceUser user, FlowClient flow, CancellationToken cancellation) =>
        await flow.WorkItemAsync(user.WorkspaceId, key, workItemKey, cancellation) is { } workItem
            ? TypedResults.Ok(workItem)
            : TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Work Item.");

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> ApprovePhase(
        string key,
        string workItemKey,
        PhaseName phase,
        [FromBody] Approval? approval,
        SignedInWorkspaceUser user,
        FlowClient flow,
        IMessageBus bus,
        CancellationToken cancellation) =>
        DecideAsync(new ApprovePhase(user.WorkspaceId, key, workItemKey, phase, user.UserId, approval?.HeldBack ?? []),
            user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> SendPhaseBack(
        string key,
        string workItemKey,
        PhaseName phase,
        SendingBack sendingBack,
        SignedInWorkspaceUser user,
        FlowClient flow,
        IMessageBus bus,
        CancellationToken cancellation) =>
        DecideAsync(new SendPhaseBack(user.WorkspaceId, key, workItemKey, phase, user.UserId, sendingBack.Comment ?? ""),
            user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> ResolveConflict(
        string key, string workItemKey, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new ResolveConflict(user.WorkspaceId, key, workItemKey, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> RetryThePreview(
        string key, string workItemKey, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new RetryThePreview(user.WorkspaceId, key, workItemKey, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> GoOnWithoutAPreview(
        string key, string workItemKey, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new GoOnWithoutAPreview(user.WorkspaceId, key, workItemKey, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> AcceptWorkItem(
        string key, string workItemKey, AcceptAtAHead accepting, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new AcceptWorkItem(user.WorkspaceId, key, workItemKey, accepting.Head ?? "", user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> WithdrawAccept(
        string key, string workItemKey, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new WithdrawAccept(user.WorkspaceId, key, workItemKey, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> FileACorrection(
        string key,
        string workItemKey,
        CorrectionToFile correcting,
        SignedInWorkspaceUser user,
        FlowClient flow,
        IMessageBus bus,
        CancellationToken cancellation) =>
        DecideAsync(new FileACorrection(user.WorkspaceId, key, workItemKey, correcting.WhatToChange ?? "", correcting.FailedChecks ?? [], user.UserId),
            user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> AddABlock(
        string key, string workItemKey, BlockToAdd adding, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new AddABlock(user.WorkspaceId, key, workItemKey, adding.BlockedBy ?? "", user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> RemoveABlock(
        string key, string workItemKey, string blockingKey, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new RemoveABlock(user.WorkspaceId, key, workItemKey, blockingKey, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> ChooseValidationMode(
        string key,
        string workItemKey,
        ValidationModeChange change,
        SignedInWorkspaceUser user,
        FlowClient flow,
        IMessageBus bus,
        CancellationToken cancellation) =>
        DecideAsync(new ChooseValidationMode(user.WorkspaceId, key, workItemKey, change.Mode, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> GoOnWithoutRun(
        string key, string workItemKey, Guid runId, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new GoOnWithoutRun(user.WorkspaceId, key, workItemKey, runId, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> GrantOneMoreFixRound(
        string key, string workItemKey, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new GrantOneMoreFixRound(user.WorkspaceId, key, workItemKey, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> LeaveFixesAsIs(
        string key, string workItemKey, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new LeaveFixesAsIs(user.WorkspaceId, key, workItemKey, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> ChangeTrack(
        string key,
        string workItemKey,
        TrackChange change,
        SignedInWorkspaceUser user,
        FlowClient flow,
        IMessageBus bus,
        CancellationToken cancellation) =>
        DecideAsync(new ChangeTrack(user.WorkspaceId, key, workItemKey, change.Track, user.UserId), user, key, workItemKey, flow, bus, cancellation);

    private static Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> AnswerQuestion(
        string key,
        string workItemKey,
        Guid questionId,
        AnswerToQuestion answer,
        SignedInWorkspaceUser user,
        FlowClient flow,
        IMessageBus bus,
        CancellationToken cancellation) =>
        DecideAsync(new AnswerQuestion(user.WorkspaceId, key, workItemKey, questionId, user.UserId, answer.Answer ?? ""),
            user, key, workItemKey, flow, bus, cancellation);

    private static async Task<Results<Ok<WorkItemDetails>, ProblemHttpResult>> DecideAsync(
        object command, SignedInWorkspaceUser user, string key, string workItemKey, FlowClient flow, IMessageBus bus, CancellationToken cancellation)
    {
        var answer = await bus.InvokeAsync<FlowAnswer>(command, cancellation, FlowClient.AnswersWithin);
        if (answer.Refusal is { } refusal)
        {
            return TypedResults.Problem(
                statusCode: refusal == FlowRefusal.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest,
                title: answer.Problem);
        }

        return TypedResults.Ok((await flow.WorkItemAsync(user.WorkspaceId, key, workItemKey, cancellation))!);
    }

    private static async Task<Results<Ok<List<ListedWorkItem>>, ProblemHttpResult>> WorkItemsOf(
        string key, SignedInWorkspaceUser user, FlowClient flow, IdentityUsers identity, CancellationToken cancellation)
    {
        if (await flow.WorkItemsOfAsync(user.WorkspaceId, key, cancellation) is not { } workItems)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Project.");
        }

        return TypedResults.Ok(await ListedAsync(workItems, user, identity, cancellation));
    }

    private static async Task<Ok<List<ListedWorkItem>>> WorkItemsOfTheWorkspace(
        [FromQuery] WorkItemState[]? state,
        [FromQuery] PhaseName[]? phase,
        [FromQuery] string[]? project,
        [FromQuery] Guid? delegatingUser,
        SignedInWorkspaceUser user,
        FlowClient flow,
        IdentityUsers identity,
        CancellationToken cancellation)
    {
        var filters = QueryString.Create([
            .. (state ?? []).Select(s => KeyValuePair.Create("state", (string?)s.ToString())),
            .. (phase ?? []).Select(p => KeyValuePair.Create("phase", (string?)p.ToString())),
            .. (project ?? []).Select(p => KeyValuePair.Create("project", (string?)p)),
            .. delegatingUser is { } userId ? [KeyValuePair.Create("delegatingUser", (string?)userId.ToString())] : Array.Empty<KeyValuePair<string, string?>>(),
        ]);
        var workItems = await flow.WorkItemsOfTheWorkspaceAsync(user.WorkspaceId, filters, cancellation);
        return TypedResults.Ok(await ListedAsync(workItems, user, identity, cancellation));
    }

    private static async Task<List<ListedWorkItem>> ListedAsync(
        List<WorkItemSummary> workItems, SignedInWorkspaceUser user, IdentityUsers identity, CancellationToken cancellation)
    {
        var users = workItems.Any(w => w.DelegatingUserId is not null)
            ? (await identity.UsersOfAsync(user.WorkspaceId, cancellation)).ToDictionary(u => u.UserId, u => u.Name)
            : [];
        return [.. workItems.Select(w => new ListedWorkItem(
            w.Key,
            w.Title,
            w.ProjectKey,
            w.RequestId,
            w.Request,
            w.DelegatingUserId is { } delegating
                ? new DelegatingUser(delegating, users.GetValueOrDefault(delegating, "a User no longer in the Workspace"))
                : null,
            w.OpenedAt,
            w.State,
            w.Phase,
            w.Track,
            w.RootKey,
            w.Waiting,
            w.DoneAt,
            w.PreviewAddress,
            w.FollowsUpKey))];
    }
}
