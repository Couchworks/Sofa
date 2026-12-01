using Sofa.AppGateway.GitHubReturns;

namespace Sofa.AppGateway.Access;

public sealed record GitHubReturnPlace(GitHubReturnTo To, string Query);
