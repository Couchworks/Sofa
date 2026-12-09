using System.Text.RegularExpressions;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;

namespace Sofa.Execution.Levels;

public static partial class LevelMapping
{
    public const int LongestModel = 100;

    private static readonly IReadOnlyList<MappedModel> Defaults =
    [
        new(Vendor.Anthropic, Level.Easy, "haiku", null),
        new(Vendor.Anthropic, Level.Medium, "sonnet", null),
        new(Vendor.Anthropic, Level.Hard, "opus", null),
        new(Vendor.OpenAI, Level.Easy, "gpt-6.1-terra", ReasoningEffort.Low),
        new(Vendor.OpenAI, Level.Medium, "gpt-6.1-sol", ReasoningEffort.Medium),
        new(Vendor.OpenAI, Level.Hard, "gpt-6-astra", ReasoningEffort.High),
    ];

    public static IReadOnlyList<MappedModel> Of(IEnumerable<MappedModel> changed)
    {
        var changes = changed.ToDictionary(mapped => (mapped.Vendor, mapped.Level));
        return [.. Defaults.Select(mapped => changes.GetValueOrDefault((mapped.Vendor, mapped.Level), mapped))];
    }

    public static MappedModel For(IEnumerable<MappedModel> mapping, Vendor vendor, Level level) =>
        mapping.Single(mapped => mapped.Vendor == vendor && mapped.Level == level);

    public static string? ProblemWith(MapLevel command) =>
        !Enum.IsDefined(command.Vendor) ? "Sofa knows no such vendor."
        : !Enum.IsDefined(command.Level) ? "A Level is Easy, Medium or Hard."
        : command.ReasoningEffort is { } effort && !Enum.IsDefined(effort) ? "A reasoning effort is Low, Medium or High, or the model's own."
        : ModelProblem(command.Vendor, command.Model);

    private static string? ModelProblem(Vendor vendor, string? model) =>
        model is null || model.Length > LongestModel ? $"A model's name has at most {LongestModel} characters."
        : vendor switch
        {
            Vendor.Anthropic when !AnthropicModel().IsMatch(model) =>
                "An Anthropic model is opus, sonnet or haiku, or a full model name such as claude-opus-5-5.",
            Vendor.OpenAI when !OpenAIModel().IsMatch(model) =>
                "An OpenAI model is named in lower case, such as gpt-6-astra.",
            _ => null,
        };

    [GeneratedRegex("^(opus|sonnet|haiku|claude-[a-z0-9]+(-[a-z0-9]+)*)$")]
    private static partial Regex AnthropicModel();

    [GeneratedRegex("^[a-z0-9]+([.-][a-z0-9]+)*$")]
    private static partial Regex OpenAIModel();
}
