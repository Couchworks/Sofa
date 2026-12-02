namespace Sofa.Flow.Labels;

public static class LabelPrinter
{
    public static string Print(Label label, bool shout)
    {
        var name = label.Name.Trim();
        var colour = label.Colour switch
        {
            LabelColour.Red => "red",
            LabelColour.Green => "green",
            _ => throw new ArgumentOutOfRangeException(nameof(label)),
        };
        var printed = shout ? $"{name.ToUpperInvariant()} ({colour})" : $"{name} ({colour})";
        return printed.Length > 40 ? printed[..40] : printed;
    }
}
