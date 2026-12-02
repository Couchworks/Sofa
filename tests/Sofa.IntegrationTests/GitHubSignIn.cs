namespace Sofa.IntegrationTests;

public sealed record GitHubSignIn(Tokens? Tokens, string LandedOn, string GitHubState);
