using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Execution.Data;

namespace Sofa.Execution.Levels;

public static class LevelMappingQueries
{
    public static async Task<IReadOnlyList<MappedModel>> MappingOfAsync(this ExecutionDb db, Guid workspaceId, CancellationToken cancellation) =>
        LevelMapping.Of((await db.MappedLevels.AsNoTracking().Where(m => m.WorkspaceId == workspaceId).ToListAsync(cancellation))
            .Select(m => m.Mapped));
}
