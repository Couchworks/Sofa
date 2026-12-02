using Sofa.Code.Data;
using Sofa.Contracts.Flow;

namespace Sofa.Code.Bindings;

public static class ProjectBoundHandler
{
    public static async Task Handle(ProjectBound bound, CodeDb db, ILogger<ProjectBound> logger, CancellationToken cancellation) =>
        await KeptBindings.KeepAsync(bound, db, logger, cancellation);
}
