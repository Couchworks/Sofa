using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Code;
using Sofa.Knowledge.Data;
using Sofa.Knowledge.GitHub;
using Sofa.Knowledge.Proposals;
using Wolverine;

namespace Sofa.Knowledge.Publishing;

public static class PublishHandler
{
    public const string Queue = "publishes";

    public static async Task<OutgoingMessages> Handle(
        WriteThePublish writing, KnowledgeDb db, Publishes publishes, GitHubContents gitHub, ILogger<WriteThePublish> logger, CancellationToken cancellation)
    {
        if (await db.Publishes.FindAsync([writing.PublishId], cancellation) is not { State: PublishState.Writing } publish)
        {
            return [];
        }

        var binding = await db.Bindings.AsNoTracking().SingleOrDefaultAsync(b => b.ProjectId == publish.ProjectId, cancellation);
        if (binding is not { Keeps: true })
        {
            logger.LogWarning("Knowledge wrote nothing of {Key}'s accepted proposals: its Project keeps no Knowledge any more", publish.WorkItemKey);
            return [];
        }

        var proposals = await publishes.ProposalsOfAsync(publish, cancellation);
        var read = await gitHub.ReadAsync(binding, null, cancellation);
        var sending = publish.Write(binding, read, proposals);
        logger.LogInformation("Knowledge wrote {Files} of {Key}'s accepted proposals from {Repository}'s main branch at {Head}, and sends Code its Publish {PublishId}",
            string.Join(", ", sending.Files.Select(f => f.Path)), publish.WorkItemKey, binding.Repository, read.Commit, publish.Id);
        return [sending];
    }

    public static async Task<OutgoingMessages> Handle(
        PublishAnswer answer, KnowledgeDb db, Publishes publishes, ProposalLookups projects, TimeProvider time, ILogger<PublishAnswer> logger,
        CancellationToken cancellation)
    {
        if (await db.Publishes.FindAsync([answer.PublishId], cancellation) is not { } publish || publish.WorkspaceId != answer.WorkspaceId)
        {
            return [];
        }

        var proposals = await publishes.ProposalsOfAsync(publish, cancellation);
        var now = time.GetUtcNow();
        var outgoing = new OutgoingMessages();
        switch (answer.Outcome)
        {
            case PublishOutcome.Opened when answer.PullRequestUrl is { } opened:
                publish.Opened(opened, proposals);
                logger.LogInformation("{Key}'s Publish {PublishId} is open as {PullRequest}", publish.WorkItemKey, publish.Id, opened);
                break;
            case PublishOutcome.Merged when publish.Merged(answer.PullRequestUrl ?? publish.PullRequestUrl ?? "", answer.MergeCommit, proposals, now) is { } published:
                outgoing.Add(published);
                if (publish.LeavingTheAdmins(now) is { } leaving)
                {
                    outgoing.Add(leaving);
                }

                logger.LogInformation("{Key}'s Publish {PublishId} merged, so its proposals are Published: {Headings}",
                    publish.WorkItemKey, publish.Id, string.Join("; ", published.Proposals.Select(p => p.Heading)));
                break;
            case PublishOutcome.MainBranchMoved when publish.State is PublishState.Sent or PublishState.Open:
                var again = publish.Withdraw(proposals, now);
                db.Publishes.Add(again);
                outgoing.Add(new WriteThePublish(again.Id));

                logger.LogInformation("{Key}'s Publish {PublishId} is withdrawn: {Why} Knowledge writes it again", publish.WorkItemKey, publish.Id, answer.Why);
                break;
            case PublishOutcome.MergeRefused when publish.Refused(answer.Why ?? "", answer.PullRequestUrl, await projects.KeyOfAsync(publish.ProjectId, cancellation), now) is { } awaits:
                outgoing.Add(awaits);
                logger.LogWarning("{Key}'s Publish {PublishId} waits for the Workspace's Admins: {Why}", publish.WorkItemKey, publish.Id, answer.Why);
                break;
        }

        return outgoing;
    }
}
