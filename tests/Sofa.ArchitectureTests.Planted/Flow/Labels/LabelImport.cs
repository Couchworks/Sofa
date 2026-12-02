namespace Sofa.Flow.Labels;

public static class LabelImport
{
    public static IReadOnlyList<string> From(LabelImportOptions options) => options.Names;
}

public sealed class LabelImportOptions
{
    public const string Section = "LabelImport";

    public IReadOnlyList<string> Names { get; set; } = [];
}
