using Sofa.Knowledge.Reading;

namespace Sofa.Knowledge.GitHub;

public sealed record KnowledgeOnGitHub(string Commit, bool Read, string? Glossary, IReadOnlyList<DecisionFile> Decisions);
