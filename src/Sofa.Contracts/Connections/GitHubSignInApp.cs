namespace Sofa.Contracts.Connections;

public sealed record GitHubSignInApp(string ClientId, string AuthorizeAddress, string CallbackAddress);
