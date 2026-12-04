namespace Sofa.Flow.WorkItems;

public sealed class PreviewOptions
{
    public const string Section = "Previews";

    public TimeSpan WaitAtMost { get; set; } = TimeSpan.FromMinutes(30);
}
