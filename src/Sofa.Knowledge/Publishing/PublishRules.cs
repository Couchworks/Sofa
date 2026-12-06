using Sofa.Contracts.Code;
using Sofa.Knowledge.Bindings;
using Sofa.Knowledge.GitHub;
using Sofa.Knowledge.Proposals;
using Sofa.Knowledge.Reading;

namespace Sofa.Knowledge.Publishing;

public static class PublishRules
{
    private const int ShortCommit = 7;
    private const string PullRequests = "/pull/";

    public static WrittenKnowledge Write(KeptBinding binding, KnowledgeOnGitHub read, IReadOnlyList<KeptProposal> proposals)
    {
        var files = new List<KnowledgeFile>();
        var paths = new List<PublishedPath>();
        var decisions = read.Decisions
            .Select(file => (File: file, Number: DecisionRules.NumberOf(file.Name)))
            .Where(numbered => numbered.Number is not null)
            .ToDictionary(numbered => numbered.Number!.Value, numbered => numbered.File);
        var next = decisions.Keys.DefaultIfEmpty(0).Max() + 1;
        var glossary = read.Glossary;
        foreach (var proposal in proposals)
        {
            if (proposal.Decision is { } decision)
            {
                var number = next++;
                var path = DecisionWritingRules.PathOf(binding.DecisionsFolder, number, decision);
                Put(files, path, DecisionWritingRules.TextOf(decision));
                if (decision.Supersedes is { } superseded && decisions.TryGetValue(superseded, out var file))
                {
                    var supersededPath = $"{binding.DecisionsFolder}{file.Name}";
                    Put(files, supersededPath, DecisionWritingRules.Superseded(files.SingleOrDefault(f => f.Path == supersededPath)?.Content ?? file.Text, number));
                }

                paths.Add(new PublishedPath(proposal.Id, path));
            }
            else if (proposal.Term is { } term)
            {
                glossary = GlossaryRules.With(glossary, term);
                Put(files, binding.GlossaryFile, glossary);
                paths.Add(new PublishedPath(proposal.Id, binding.GlossaryFile));
            }
        }

        return new WrittenKnowledge(files, paths);
    }

    public static string TitleOf(string workItemKey, IReadOnlyList<KeptProposal> proposals) =>
        proposals is [var one]
            ? $"Publish {workItemKey}'s {(one.Decision is { } decision ? $"decision: {decision.Title}" : $"Term: {one.Term!.Name}")}"
            : $"Publish {workItemKey}'s {proposals.Count} decisions and Terms";

    public static string BodyOf(string workItemKey, IReadOnlyList<KeptProposal> proposals, IReadOnlyList<PublishedPath> paths, string fromHead) =>
        $"""
        Sofa Publishes what was accepted of {workItemKey}'s proposals into the Project's Knowledge:

        {string.Join('\n', proposals.Select(p => $"- {p.Heading}, in `{paths.SingleOrDefault(path => path.ProposalId == p.Id)?.Path}`"))}

        Written from the main branch at {fromHead[..Math.Min(ShortCommit, fromHead.Length)]}. Sofa merges it through its merge queue, or writes it again if the main branch moves first.
        """.ReplaceLineEndings("\n");

    public static string LinkOf(string pullRequestUrl, string commit, string path)
    {
        var at = pullRequestUrl.LastIndexOf(PullRequests, StringComparison.Ordinal);
        var repository = at < 0 ? pullRequestUrl : pullRequestUrl[..at];
        return $"{repository}/blob/{commit}/{path}";
    }

    private static void Put(List<KnowledgeFile> files, string path, string content)
    {
        var at = files.FindIndex(file => file.Path == path);
        if (at < 0)
        {
            files.Add(new KnowledgeFile(path, content));
            return;
        }

        files[at] = new KnowledgeFile(path, content);
    }
}
