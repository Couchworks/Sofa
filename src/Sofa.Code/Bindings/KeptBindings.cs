using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Contracts.Flow;

namespace Sofa.Code.Bindings;

public static class KeptBindings
{
    public static async Task<CodeBinding?> KeepAsync(ProjectBound bound, CodeDb db, ILogger logger, CancellationToken cancellation)
    {
        var kept = await db.Bindings.FindAsync([bound.ProjectId], cancellation);
        if (!BindingRules.IsNewerThanKept(kept, bound))
        {
            return kept;
        }

        var binding = BindingRules.Keep(kept, bound);
        if (kept is null)
        {
            db.Bindings.Add(binding);
        }

        logger.LogInformation("Project {Key}'s code is in {Repositories} (binding version {Version})",
            binding.ProjectKey, binding.Removed ? "no Repositories" : string.Join(", ", binding.Repositories), binding.Version);
        return binding;
    }

    public static async Task<List<CodeBinding>> HoldingAsync(
        CodeDb db, Guid workspaceId, Guid connectionId, string repository, CancellationToken cancellation) =>
        (await db.Bindings.Where(b => b.WorkspaceId == workspaceId && b.ConnectionId == connectionId && !b.Removed).ToListAsync(cancellation))
        .Where(b => BindingRules.Holds(b, workspaceId, connectionId, repository))
        .ToList();
}
