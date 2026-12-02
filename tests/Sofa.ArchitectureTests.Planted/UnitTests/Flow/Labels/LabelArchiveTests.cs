namespace Sofa.UnitTests.Flow;

public sealed class LabelArchiveTests
{
    public int Nothing_is_archived_at_first() => new Fakes.FakeLabelShelf().Labels.Count;
}
