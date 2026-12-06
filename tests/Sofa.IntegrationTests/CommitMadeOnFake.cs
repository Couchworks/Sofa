namespace Sofa.IntegrationTests;

public sealed record CommitMadeOnFake(string Repository, string Sha, string Message, IReadOnlyList<string> Parents, IReadOnlyDictionary<string, string> Files);
