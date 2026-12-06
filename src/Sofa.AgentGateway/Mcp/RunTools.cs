using System.ComponentModel;
using ModelContextProtocol.Server;
using Sofa.AgentGateway.Knowledge;
using Sofa.AgentGateway.WorkItems;
using Sofa.Contracts.AgentGateway;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using Wolverine;

namespace Sofa.AgentGateway.Mcp;

[McpServerToolType]
public sealed class RunTools(
    IHttpContextAccessor http, IMessageBus bus, FlowWorkItems flow, IntakeRequests intake, RecordsContributions records, KnowledgeReads knowledge)
{
    public static readonly TimeSpan ExecutionEndsTheRunWithin = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan ExecutionKeepsTheContributionWithin = TimeSpan.FromMinutes(3);

    private RunDetails Run => OnlyWhileTheRunRuns.RunServedTo(http.HttpContext!);

    [McpServerTool(Name = SofaTools.ReadWorkItemName, ReadOnly = true, Idempotent = true)]
    [Description("Reads this Run's Work Item: its Request as it is now on its issue, its Questions with their answers, the decisions and Terms it proposed with their state, and the Contributions of earlier Runs. Call it first. A large Work Item reads in parts, each saying how to read the next: read every part.")]
    public async Task<string> ReadWorkItem(
        CancellationToken cancellation,
        [Description("Which part to read, from 1; leave it out for the first.")] int part = 1)
    {
        var run = Run;
        if (await flow.WorkItemAsync(run.WorkspaceId, run.WorkItemId, cancellation) is not { } workItem)
        {
            return WorkItemText.NoWorkItem(run);
        }

        var request = intake.RequestNowAsync(run.WorkspaceId, workItem.RequestId, cancellation);
        var contributions = records.OnAsync(run.WorkspaceId, workItem.Id, cancellation);
        var root = RootOfAsync(run, workItem, cancellation);
        var proposals = knowledge.ProposalsOfAsync(run.WorkspaceId, workItem.Id, cancellation);
        return WorkItemText.Part(new WorkItemRead(run, workItem, await request, await contributions, await root, await proposals), part);
    }

    private async Task<RootRead?> RootOfAsync(RunDetails run, WorkItemDetails workItem, CancellationToken cancellation)
    {
        if (workItem is not { Root: { } root, Part: { } part })
        {
            return null;
        }

        var contributions = await records.OnAsync(run.WorkspaceId, root.Id, cancellation);
        return new RootRead(root.Key, [.. contributions.Where(c => part.RunsOfItsRootItReads.Contains(c.RunId))]);
    }

    [McpServerTool(Name = SofaTools.AskName, Destructive = false, Idempotent = false)]
    [Description("Ends this Run with a Question for a User, when you can't go on without their answer. It is posted on the Request's issue; a new Run reads the answer. Stop once it is asked.")]
    public async Task<string> Ask(
        [Description("The Question, in Markdown: one thing to decide, with what you'd choose and why.")] string question,
        CancellationToken cancellation)
    {
        var run = Run;
        var answer = await bus.InvokeAsync<RunAnswer>(
            new EndRunWithQuestion(run.Id, run.AgentId, Guid.CreateVersion7(), question), cancellation, ExecutionEndsTheRunWithin);
        return answer.Refusal is null
            ? "Your Question is asked and the Run has ended. Stop now."
            : $"The Question wasn't asked: {answer.Problem}";
    }

    [McpServerTool(Name = SofaTools.FinishName, Destructive = false, Idempotent = false)]
    [Description("Ends this Run with one of its Phase's Outcomes, named in the Brief, and your Contribution in Markdown, with files from your working directory attached, such as screenshots. A Reviewer passes its Findings, the Review's triage its settlements, a Run writing the plan the child Work Items it splits the work into, a Showcase its checks, and a Spec or a Run writing the plan the decisions and Terms it proposes. Call it once, last, then stop.")]
    public async Task<string> Finish(
        [Description("One of this Phase's Outcomes, as the Brief names them.")] string outcome,
        [Description("Your Contribution, in Markdown: what you made, and the reasoning later Runs need.")] string contribution,
        [Description("Paths of files in your working directory to attach, such as screenshots; none if there are none.")] string[]? attachments,
        CancellationToken cancellation,
        [Description("Only for a Reviewer in the Review Phase: each issue you found, or none.")] RaisedFinding[]? findings = null,
        [Description("Only for the Review's triage: every Finding of the round settled by its number as `fix`, `follow-up` or `dismiss`, with its reason.")] SettlementOfAFinding[]? settlements = null,
        [Description("Only for a Run writing the plan in the Plan Phase: the child Work Items the work splits into, in order, each with the children blocking it by their place in this list; none, or one, to build the Work Item as it is.")] PlannedChild[]? children = null,
        [Description("Only for a Showcase: one check per acceptance criterion, each with its criterion, where to look in the Preview, its steps and its screenshot's path, which you attach too.")] ShowcaseCheck[]? checks = null,
        [Description("Only for a Spec or a Run writing the plan, of a Project keeping Knowledge: the new decisions and Terms it proposes for the Project's Knowledge; none if it proposes none.")] Proposals? proposals = null)
    {
        var run = Run;
        var answer = await bus.InvokeAsync<RunAnswer>(
            new FinishRun(run.Id, run.AgentId, outcome, contribution, attachments ?? [], findings, settlements, children, checks, proposals), cancellation,
            ExecutionKeepsTheContributionWithin);
        return answer.Refusal is null
            ? "Your Contribution is kept and the Run has finished. Stop now."
            : $"The Run wasn't finished: {answer.Problem}";
    }
}
