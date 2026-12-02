namespace Sofa.Flow.Labels;

public sealed class LabelPrinter : ILabelPrinter
{
    public string Print(Label label) => label.ToString() ?? "";
}
