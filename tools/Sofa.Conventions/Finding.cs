namespace Sofa.Conventions;

public sealed record Finding(Level Level, string? Path, int Line, string Message)
{
    public string Annotation =>
        Path is null
            ? $"::{Command}::{Message}"
            : $"::{Command} file={Path},line={Line}::{Path}:{Line} {Message}";

    private string Command => Level.ToString().ToLowerInvariant();
}
