namespace Sofa.Flow.Labels;

public sealed record Label(string Name, LabelColour Colour);

public enum LabelColour
{
    Red,
    Green,
}
