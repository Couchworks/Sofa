namespace Sofa.Contracts.Identity;

public sealed record GitHubLinkStarted(string AuthorizeUrl, string State);
