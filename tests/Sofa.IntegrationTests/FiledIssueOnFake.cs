namespace Sofa.IntegrationTests;

public sealed record FiledIssueOnFake(string Repository, long Number, string Url, string Title, string Body, IReadOnlyList<string> Labels);
