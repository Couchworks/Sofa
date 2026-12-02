using Sofa.Flow.Data;

namespace Sofa.Flow.Labels;

public static class LabelHandler
{
    public static LabelRenamed Handle(RenameLabel rename, FlowDb db)
    {
        db.Names.Remove(rename.From);
        db.Names.Add(rename.To);
        return new LabelRenamed(rename.To);
    }

    public static async Task<LabelRenamed> Handle(AddLabel add, FlowDb db, CancellationToken cancellation)
    {
        db.Names.Add(add.Name);
        await db.SaveChangesAsync(cancellation);
        return new LabelRenamed(add.Name);
    }
}
