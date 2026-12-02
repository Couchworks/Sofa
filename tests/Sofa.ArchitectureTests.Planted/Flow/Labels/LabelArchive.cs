namespace Sofa.Flow.Labels;

public static class LabelArchive
{
    public static LabelRenamed Handle(RenameLabel rename) => new(rename.To);
}
