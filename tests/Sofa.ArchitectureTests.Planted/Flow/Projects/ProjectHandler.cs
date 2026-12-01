using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;

namespace Sofa.Flow.Projects;

public static class ProjectHandler
{
    public static object[] Handle(RenameProject rename) =>
        [new ProjectNamed(rename.Key, rename.Name), new MergeBranch($"sofa/{rename.Key}")];

    public static ProjectCard Handle(BranchPushed pushed) => new(pushed.Branch, pushed.Branch);
}
