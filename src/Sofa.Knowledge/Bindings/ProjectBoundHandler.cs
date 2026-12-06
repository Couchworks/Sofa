using Sofa.Contracts.Flow;
using Sofa.Knowledge.Data;

namespace Sofa.Knowledge.Bindings;

public static class ProjectBoundHandler
{
    public static async Task Handle(ProjectBound bound, KnowledgeDb db, ILogger<ProjectBound> logger, CancellationToken cancellation)
    {
        var kept = await db.Bindings.FindAsync([bound.ProjectId], cancellation);
        if (!BindingRules.IsNewerThanKept(kept, bound))
        {
            return;
        }

        var binding = BindingRules.Keep(kept, bound);
        if (kept is null)
        {
            db.Bindings.Add(binding);
        }

        if (binding.Keeps)
        {
            logger.LogInformation("Project {Key} keeps its Knowledge in {Repository}: decisions in {Folder}, glossary in {Glossary} (binding version {Version})",
                binding.ProjectKey, binding.Repository, binding.DecisionsFolder, binding.GlossaryFile, binding.Version);
            return;
        }

        logger.LogInformation("Project {Key} keeps no Knowledge (binding version {Version})", binding.ProjectKey, binding.Version);
    }
}
