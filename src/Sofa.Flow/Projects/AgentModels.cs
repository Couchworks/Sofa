using System.Text.RegularExpressions;

namespace Sofa.Flow.Projects;

public static partial class AgentModels
{
    public const string Opus = "opus";
    public const string Sonnet = "sonnet";
    public const string Haiku = "haiku";

    public static string? Problem(string? model) =>
        model is not null && Model().IsMatch(model)
            ? null
            : "A model is opus, sonnet or haiku, or a full model name such as claude-opus-5-5.";

    [GeneratedRegex("^(opus|sonnet|haiku|claude-[a-z0-9]+(-[a-z0-9]+)*)$")]
    private static partial Regex Model();
}
