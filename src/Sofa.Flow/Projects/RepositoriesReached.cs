namespace Sofa.Flow.Projects;

public sealed record RepositoriesReached(IReadOnlyDictionary<Guid, IReadOnlyList<string>> ByConnection, string? Problem);
