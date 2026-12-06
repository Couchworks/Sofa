using System.Globalization;
using Sofa.Contracts.Knowledge;

namespace Sofa.AgentGateway.Knowledge;

public static class KnowledgeText
{
    public static string Of(GlossaryRead glossary) =>
        glossary.Text is { } text
            ? $"The glossary, {glossary.File} of {glossary.Repository} at {TheHead(glossary.Commit)}:\n\n{text}"
            : $"The glossary file {glossary.File} isn't in {glossary.Repository} at {TheHead(glossary.Commit)}: the Project has no Terms yet.";

    public static string Of(DecisionsRead decisions) =>
        decisions.Decisions.Count == 0
            ? $"No decisions are in {decisions.Folder} of {decisions.Repository} at {TheHead(decisions.Commit)} yet."
            : $"""
              The decisions in {decisions.Folder} of {decisions.Repository} at {TheHead(decisions.Commit)}:

              {string.Join('\n', decisions.Decisions.Select(d => $"- {Numbered(d.Number)}: {d.Title}{(d.Superseded ? " (superseded)" : "")}"))}

              Read one with read_decision and its number.
              """;

    public static string Of(DecisionRead decision) =>
        $"Decision {Numbered(decision.Number)}, {decision.File} of {decision.Repository} at {TheHead(decision.Commit)}:\n\n{decision.Text}";

    private static string Numbered(int number) => number.ToString("D4", CultureInfo.InvariantCulture);

    private static string TheHead(string commit) => $"the main branch's head ({commit[..Math.Min(7, commit.Length)]})";
}
