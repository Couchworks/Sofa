namespace Sofa.AppGateway.GitHubReturns;

public sealed class GitHubReturnOptions
{
    public const string Section = "GitHubReturns";
    public const int ShortestSigningKey = 32;

    public string SigningKey { get; set; } = "";

    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMinutes(30);
}
