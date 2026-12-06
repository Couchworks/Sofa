using Microsoft.EntityFrameworkCore;
using Sofa.Knowledge.Data;

namespace Sofa.Knowledge.Proposals;

public sealed class ProposalLookups(KnowledgeDb db)
{
    public async Task<string> KeyOfAsync(Guid projectId, CancellationToken cancellation) =>
        await db.Bindings.Where(b => b.ProjectId == projectId).Select(b => b.ProjectKey).SingleOrDefaultAsync(cancellation) ?? "";

    public async Task<PlansGate> GateOfAsync(Guid workspaceId, Guid workItemId, CancellationToken cancellation)
    {
        if (await db.PlansGates.FindAsync([workItemId], cancellation) is { } gate)
        {
            return gate;
        }

        var made = new PlansGate { WorkItemId = workItemId, WorkspaceId = workspaceId };
        db.PlansGates.Add(made);
        return made;
    }
}
