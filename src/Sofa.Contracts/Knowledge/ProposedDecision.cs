using System.ComponentModel;

namespace Sofa.Contracts.Knowledge;

public sealed record ProposedDecision(
    [property: Description("Its title, on one line, saying what is decided, such as \"Saved filters live in the browser's storage\".")] string Title,
    [property: Description("Its context, in Markdown: what made deciding it necessary.")] string Context,
    [property: Description("What is decided, in Markdown.")] string Decision,
    [property: Description("The options considered and why each was left, in Markdown, such as a list.")] string ConsideredOptions,
    [property: Description("Its consequences, in Markdown, such as a list.")] string Consequences,
    [property: Description("The number of the Project's decision it supersedes, if it supersedes one; none otherwise.")] int? Supersedes = null);
