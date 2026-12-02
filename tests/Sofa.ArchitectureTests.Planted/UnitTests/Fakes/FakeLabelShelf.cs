using Sofa.Flow.Labels;

namespace Sofa.UnitTests.Fakes;

public sealed class FakeLabelShelf(params Label[] labels) : ILabelShelf
{
    public IReadOnlyList<Label> Labels => labels;
}
