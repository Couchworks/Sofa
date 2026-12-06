using Sofa.Contracts.Code;

namespace Sofa.Knowledge.Publishing;

public sealed record WrittenKnowledge(IReadOnlyList<KnowledgeFile> Files, IReadOnlyList<PublishedPath> Paths);
