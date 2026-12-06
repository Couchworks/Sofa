using Sofa.Contracts.Code;
using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Bindings;
using Sofa.Knowledge.GitHub;
using Sofa.Knowledge.Proposals;

namespace Sofa.Knowledge.Publishing;

public sealed class Publish
{
    private const string AtTheMainBranch = "HEAD";

    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required Guid ProjectId { get; init; }

    public required Guid WorkItemId { get; init; }

    public string? WorkItemKey { get; init; }

    public List<Guid> ProposalIds { get; private set; } = [];

    public PublishState State { get; private set; } = PublishState.Writing;

    public string Title { get; private set; } = "";

    public string? FromHead { get; private set; }

    public List<PublishedPath> Paths { get; private set; } = [];

    public string? PullRequestUrl { get; private set; }

    public string? WhyRefused { get; private set; }

    public DateTimeOffset? RefusedAt { get; private set; }

    public Guid? Replaces { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? ConcludedAt { get; private set; }

    public uint Version { get; private set; }

    public static Publish Of(IReadOnlyList<KeptProposal> accepted, DateTimeOffset now, Guid? replaces = null)
    {
        var publish = new Publish
        {
            Id = Guid.CreateVersion7(now),
            WorkspaceId = accepted[0].WorkspaceId,
            ProjectId = accepted[0].ProjectId,
            WorkItemId = accepted[0].WorkItemId,
            WorkItemKey = accepted[0].WorkItemKey,
            ProposalIds = [.. accepted.Select(p => p.Id)],
            Replaces = replaces,
            StartedAt = now,
        };
        foreach (var proposal in accepted)
        {
            proposal.PublishWith(publish.Id);
        }

        return publish;
    }

    public PublishKnowledge Write(KeptBinding binding, KnowledgeOnGitHub read, IReadOnlyList<KeptProposal> proposals)
    {
        var written = PublishRules.Write(binding, read, proposals);
        var key = WorkItemKey ?? "";
        (State, FromHead, Paths, Title) = (PublishState.Sent, read.Commit, [.. written.Paths], PublishRules.TitleOf(key, proposals));
        return new PublishKnowledge(Id, WorkspaceId, ProjectId, binding.ConnectionId, binding.Repository, key, read.Commit, written.Files,
            Title, PublishRules.BodyOf(key, proposals, written.Paths, read.Commit));
    }

    public void Opened(string pullRequestUrl, IReadOnlyList<KeptProposal> proposals)
    {
        if (State != PublishState.Sent)
        {
            return;
        }

        (State, PullRequestUrl) = (PublishState.Open, pullRequestUrl);
        foreach (var proposal in proposals)
        {
            proposal.PublishingIn(pullRequestUrl);
        }
    }

    public KnowledgePublished? Merged(string pullRequestUrl, string? mergeCommit, IReadOnlyList<KeptProposal> proposals, DateTimeOffset at)
    {
        if (State is not (PublishState.Sent or PublishState.Open or PublishState.Refused))
        {
            return null;
        }

        (State, PullRequestUrl, ConcludedAt) = (PublishState.Merged, pullRequestUrl, at);
        foreach (var proposal in proposals)
        {
            proposal.Published(pullRequestUrl);
        }

        var published = ProposalIds
            .Select(id => (Proposal: proposals.SingleOrDefault(p => p.Id == id), Path: Paths.SingleOrDefault(p => p.ProposalId == id)?.Path))
            .Where(each => each.Proposal is not null && each.Path is not null)
            .Select(each => new PublishedProposal(each.Proposal!.Heading, each.Path!, PublishRules.LinkOf(pullRequestUrl, mergeCommit ?? AtTheMainBranch, each.Path!)))
            .ToList();
        return new KnowledgePublished(Id, WorkspaceId, ProjectId, WorkItemId, WorkItemKey ?? "", pullRequestUrl, published);
    }

    public PublishAwaitsAdmin? Refused(string why, string? pullRequestUrl, string projectKey, DateTimeOffset at)
    {
        if (State is not (PublishState.Sent or PublishState.Open))
        {
            return null;
        }

        (State, WhyRefused, RefusedAt, PullRequestUrl) = (PublishState.Refused, why, at, PullRequestUrl ?? pullRequestUrl);
        return new PublishAwaitsAdmin(Id, WorkspaceId, ProjectId, projectKey, WorkItemKey ?? "", Title, why, PullRequestUrl ?? "", at);
    }

    public PublishNoLongerAwaitsAdmin? LeavingTheAdmins(DateTimeOffset at) =>
        RefusedAt is not null && State is PublishState.Merged or PublishState.Withdrawn ? new(Id, WorkspaceId, at) : null;

    public Publish Withdraw(IReadOnlyList<KeptProposal> proposals, DateTimeOffset at)
    {
        (State, ConcludedAt) = (PublishState.Withdrawn, at);
        foreach (var proposal in proposals)
        {
            proposal.PublishingIn(null);
        }

        return Of(proposals, at, Id);
    }
}
