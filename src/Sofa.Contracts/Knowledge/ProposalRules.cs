using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Knowledge;

public static class ProposalRules
{
    public const int MostProposals = 10;
    public const int LongestTitle = 200;
    public const int LongestName = 100;
    public const int LongestText = 10_000;
    public const int MostAvoided = 10;

    public static bool MayPropose(PhaseName phase, PatternStep step) =>
        phase is PhaseName.Spec or PhaseName.Plan && step is PatternStep.Solo or PatternStep.Synthesis or PatternStep.Revision;

    public static bool IsNone(Proposals? proposals) => proposals is null || proposals.DecisionsProposed.Count + proposals.TermsProposed.Count == 0;

    public static string? ProblemWith(Proposals proposals) =>
        proposals.DecisionsProposed.Count + proposals.TermsProposed.Count > MostProposals
            ? $"A Run proposes at most {MostProposals} decisions and Terms together; propose the ones that matter most."
            : proposals.DecisionsProposed.Select((decision, at) => ProblemWith(decision, at + 1)).FirstOrDefault(problem => problem is not null)
                ?? proposals.TermsProposed.Select((term, at) => ProblemWith(term, at + 1)).FirstOrDefault(problem => problem is not null);

    private static string? ProblemWith(ProposedDecision decision, int place) =>
        !IsALine(decision.Title, LongestTitle) ? $"Decision {place} needs a title of 1 to {LongestTitle} characters on one line."
        : !IsText(decision.Context) ? $"Decision {place} needs its context, of 1 to {LongestText} characters of Markdown."
        : !IsText(decision.Decision) ? $"Decision {place} needs what it decides, of 1 to {LongestText} characters of Markdown."
        : !IsText(decision.ConsideredOptions) ? $"Decision {place} needs the options it considered, of 1 to {LongestText} characters of Markdown."
        : !IsText(decision.Consequences) ? $"Decision {place} needs its consequences, of 1 to {LongestText} characters of Markdown."
        : decision.Supersedes is < 1 ? $"Decision {place} supersedes a decision by its number, from 1."
        : null;

    private static string? ProblemWith(ProposedTerm term, int place) =>
        !IsALine(term.Name, LongestName) || term.Name.Contains('*') ? $"Term {place} needs a name of 1 to {LongestName} characters on one line, without `*`."
        : !IsText(term.Definition) ? $"Term {place} needs its definition, of 1 to {LongestText} characters."
        : !IsALine(term.Section, LongestName) ? $"Term {place} names the glossary section it belongs in, of 1 to {LongestName} characters on one line."
        : (term.Avoid ?? []).Count > MostAvoided || (term.Avoid ?? []).Any(word => !IsALine(word, LongestName))
            ? $"Term {place} avoids at most {MostAvoided} words, each of 1 to {LongestName} characters on one line."
        : term.Redefines is { } redefined && !IsALine(redefined, LongestName)
            ? $"Term {place} redefines an existing Term by its name, of 1 to {LongestName} characters on one line."
        : null;

    private static bool IsALine(string line, int longest) =>
        !string.IsNullOrWhiteSpace(line) && line.Trim().Length <= longest && !line.Any(char.IsControl);

    private static bool IsText(string text) => !string.IsNullOrWhiteSpace(text) && text.Length <= LongestText;

    public static Proposals Trimmed(Proposals proposals) => new(
        [.. proposals.DecisionsProposed.Select(d => d with
        {
            Title = d.Title.Trim(),
            Context = d.Context.Trim(),
            Decision = d.Decision.Trim(),
            ConsideredOptions = d.ConsideredOptions.Trim(),
            Consequences = d.Consequences.Trim(),
        })],
        [.. proposals.TermsProposed.Select(t => t with
        {
            Name = t.Name.Trim(),
            Definition = t.Definition.Trim(),
            Avoid = [.. (t.Avoid ?? []).Select(word => word.Trim()).Distinct()],
            Section = t.Section.Trim(),
            Redefines = t.Redefines?.Trim(),
        })]);
}
