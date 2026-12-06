using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.Flow;
using Sofa.Contracts.Knowledge;
using Wolverine;

namespace Sofa.AppGateway.Knowledge;

public static class ProposalEndpoints
{
    public static RouteGroupBuilder MapProposals(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/runs/{runId:guid}/proposals", GetProposalsOfARun)
            .WithName("GetProposalsOfARun")
            .WithSummary("The decisions and Terms the Run proposed for its Project's Knowledge, in the order it proposed them, each with its state and any reason.");

        workspace.MapGet("/projects/{key}/proposals", GetProposalsOfAProject)
            .WithName("GetProposalsOfAProject")
            .WithSummary("The decisions and Terms proposed for the Project's Knowledge, by state, those still open first, newest first within each.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapGet("/projects/{key}/work-items/{workItemKey}/proposals", GetProposalsOfAWorkItem)
            .WithName("GetProposalsOfAWorkItem")
            .WithSummary("The decisions and Terms the Work Item's Runs proposed, oldest first, each with its state and whether it waits at the plan's Gate.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapGet("/proposals/{proposalId:guid}", GetProposal)
            .WithName("GetProposal")
            .WithSummary("A decision or Term proposed for its Project's Knowledge, with its Work Item, its state and any reason.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/proposals/{proposalId:guid}/acceptance", AcceptProposal)
            .WithName("AcceptProposal")
            .WithSummary("Accepts a proposal still open, as proposed or, given its decision or Term edited, as edited.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/proposals/{proposalId:guid}/rejection", RejectProposal)
            .WithName("RejectProposal")
            .WithSummary("Rejects a proposal still open, with the reason later Runs read.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return workspace;
    }

    private static async Task<Ok<List<ProposalDetails>>> GetProposalsOfARun(
        Guid runId, SignedInWorkspaceUser user, KnowledgeClient knowledge, CancellationToken cancellation) =>
        TypedResults.Ok(await knowledge.ProposalsOfARunAsync(user.WorkspaceId, runId, cancellation));

    private static async Task<Results<Ok<List<ProposalDetails>>, ProblemHttpResult>> GetProposalsOfAProject(
        string key, SignedInWorkspaceUser user, FlowClient flow, KnowledgeClient knowledge, CancellationToken cancellation) =>
        await flow.ProjectAsync(user.WorkspaceId, key, cancellation) is { } project
            ? TypedResults.Ok(await knowledge.ProposalsOfAProjectAsync(user.WorkspaceId, project.Id, cancellation))
            : TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Project.");

    private static async Task<Results<Ok<List<ProposalDetails>>, ProblemHttpResult>> GetProposalsOfAWorkItem(
        string key, string workItemKey, SignedInWorkspaceUser user, FlowClient flow, KnowledgeClient knowledge, CancellationToken cancellation) =>
        await flow.WorkItemAsync(user.WorkspaceId, key, workItemKey, cancellation) is { } workItem
            ? TypedResults.Ok(await knowledge.ProposalsOfAWorkItemAsync(user.WorkspaceId, workItem.Id, cancellation))
            : TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Work Item.");

    private static async Task<Results<Ok<ProposalDetails>, ProblemHttpResult>> GetProposal(
        Guid proposalId, SignedInWorkspaceUser user, KnowledgeClient knowledge, CancellationToken cancellation) =>
        await knowledge.ProposalAsync(user.WorkspaceId, proposalId, cancellation) is { } proposal
            ? TypedResults.Ok(proposal)
            : NoSuchProposal;

    private static Task<Results<Ok<ProposalDetails>, ProblemHttpResult>> AcceptProposal(
        Guid proposalId, ProposalEdit? edit, SignedInWorkspaceUser user, KnowledgeClient knowledge, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new AcceptProposal(user.WorkspaceId, proposalId, user.UserId, edit?.Decision, edit?.Term), user, proposalId, knowledge, bus, cancellation);

    private static Task<Results<Ok<ProposalDetails>, ProblemHttpResult>> RejectProposal(
        Guid proposalId, ProposalRejection rejection, SignedInWorkspaceUser user, KnowledgeClient knowledge, IMessageBus bus, CancellationToken cancellation) =>
        DecideAsync(new RejectProposal(user.WorkspaceId, proposalId, user.UserId, rejection.Reason ?? ""), user, proposalId, knowledge, bus, cancellation);

    private static async Task<Results<Ok<ProposalDetails>, ProblemHttpResult>> DecideAsync(
        object command, SignedInWorkspaceUser user, Guid proposalId, KnowledgeClient knowledge, IMessageBus bus, CancellationToken cancellation)
    {
        var answer = await bus.InvokeAsync<ProposalAnswer>(command, cancellation, KnowledgeClient.AnswersWithin);
        if (answer.Refusal is { } refusal)
        {
            return TypedResults.Problem(
                statusCode: refusal == ProposalRefusal.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest,
                title: answer.Problem);
        }

        return await knowledge.ProposalAsync(user.WorkspaceId, proposalId, cancellation) is { } proposal ? TypedResults.Ok(proposal) : NoSuchProposal;
    }

    private static ProblemHttpResult NoSuchProposal =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such proposal.");
}
