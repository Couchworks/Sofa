using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Code.MergeQueue;
using Sofa.Code.Pushes;
using Wolverine;

namespace Sofa.Code.Publishes;

public sealed class CodesPublishes(CodeDb db, TimeProvider time, ILogger logger)
{
    public async Task<OutgoingMessages> ConcludeAsync(Guid publishId, MergeOutcome outcome, string why, string? mergeCommit, CancellationToken cancellation)
    {
        if (await db.Publishes.FindAsync([publishId], cancellation) is not { } publish || publish.Conclude(outcome, why, mergeCommit) is not { } answer)
        {
            return [];
        }

        var outgoing = new OutgoingMessages { answer };
        if (publish.State == PublishState.Withdrawn)
        {
            db.PushesByCode.Add(PushByCode.Leaving(publish.Repository, PushRules.Branches + publish.Branch, GitHubRepositories.NoCommit, CodesPush.Publish,
                time.GetUtcNow()));
            outgoing.Add(new WithdrawThePublish(publish.Id));
        }

        logger.LogInformation("Code's merge of {Key}'s Publish {PublishId}, {Url}: {Outcome}", publish.WorkItemKey, publish.Id, publish.Url, answer.Outcome);
        return outgoing;
    }

    public async Task<OutgoingMessages> HearAsync(PullRequestChanged changed, CancellationToken cancellation)
    {
        if (!changed.Merged || !PublishRules.IsAPublishBranch(changed.HeadBranch))
        {
            return [];
        }

        var publish = (await db.Publishes.Where(p => p.Number == changed.Number).ToListAsync(cancellation))
            .SingleOrDefault(p => p.Repository.Equals(changed.Repository, StringComparison.OrdinalIgnoreCase));
        if (publish?.MergedOnGitHub(changed.MergeCommitSha) is not { } merged)
        {
            return [];
        }

        logger.LogInformation("{Key}'s Publish {PublishId}, {Url}, was merged on GitHub", publish.WorkItemKey, publish.Id, publish.Url);
        return [merged];
    }
}
