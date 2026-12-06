using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Connections;
using Sofa.Knowledge.Bindings;
using Sofa.Knowledge.Data;

namespace Sofa.Knowledge.GitHub;

public static class GitHubEventHandler
{
    public static async Task Handle(GitHubEventReceived received, KnowledgeDb db, ILogger<GitHubEventReceived> logger, CancellationToken cancellation)
    {
        if (received is not { Event: GitHubPayloads.Push, ConnectionId: { } connectionId, WorkspaceId: { } workspaceId }
            || GitHubPayloads.MainBranchPushedIn(received.Payload) is not { } repository)
        {
            return;
        }

        var keeping = (await db.Bindings.Where(b => b.WorkspaceId == workspaceId && b.ConnectionId == connectionId && b.Keeps).ToListAsync(cancellation))
            .Where(b => BindingRules.IsPushedBy(b, workspaceId, connectionId, repository))
            .ToList();
        foreach (var binding in keeping)
        {
            binding.PushesSeen++;
            logger.LogInformation("Project {Key}'s Knowledge in {Repository} is read again at its next read: its main branch moved",
                binding.ProjectKey, repository);
        }
    }
}
