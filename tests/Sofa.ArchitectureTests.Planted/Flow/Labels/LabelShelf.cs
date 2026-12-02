namespace Sofa.Flow.Labels;

public sealed class LabelShelf : ILabelShelf
{
    public IReadOnlyList<Label> Labels { get; } = [];
}
