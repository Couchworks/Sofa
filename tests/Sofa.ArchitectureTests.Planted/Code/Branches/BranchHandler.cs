using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;

namespace Sofa.Code.Branches;

public static class BranchHandler
{
    public static BranchPushed Handle(MergeBranch merge) => new(merge.Branch);

    public static RenameProject Handle(ProjectNamed named) => new(named.Key, named.Name);
}
