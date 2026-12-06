namespace Sofa.Code.MergeQueue;

public enum MergeOutcome
{
    Merged,
    HeadMoved,
    Conflicting,
    StillMerging,
    NotMerged,
    MainBranchMoved,
}
