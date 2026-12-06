using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Data;
using Sofa.Knowledge.Proposals;

namespace Sofa.Knowledge.Publishing;

public sealed class Publishes(KnowledgeDb db)
{
    public WriteThePublish? Start(IReadOnlyList<KeptProposal> accepted, DateTimeOffset now, Guid? replaces = null)
    {
        var publishing = accepted.Where(p => p.State == ProposalState.Accepted).ToList();
        if (publishing.Count == 0)
        {
            return null;
        }

        var publish = Publish.Of(publishing, now, replaces);
        db.Publishes.Add(publish);
        return new WriteThePublish(publish.Id);
    }

    public async Task<List<KeptProposal>> ProposalsOfAsync(Publish publish, CancellationToken cancellation)
    {
        var ids = publish.ProposalIds;
        var proposals = await db.Proposals.Where(p => ids.Contains(p.Id)).ToListAsync(cancellation);
        return [.. ids.Select(id => proposals.SingleOrDefault(p => p.Id == id)).OfType<KeptProposal>()];
    }
}
